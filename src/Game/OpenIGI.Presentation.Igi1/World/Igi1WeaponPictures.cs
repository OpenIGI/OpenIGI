using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Vfs;
using OpenIGI.Formats.Ilff;
using OpenIGI.Formats.Sprites;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>
/// Project I.G.I.'s weapon pictures, the status screen's own (<see cref="StatusScreenRenderer.IconFor(string)"/>), read from
/// <c>status.res</c> the first time one is asked for; the bomb modes' bomb from the game's built-in kit.
/// </summary>
/// <param name="files">The game's files.</param>
internal sealed class Igi1WeaponPictures(VirtualFileSystem files) : IWeaponPictures
{
    private readonly Dictionary<string, SpriteAsset?> _read = new(StringComparer.Ordinal);
    private IresArchive? _archive;
    private bool _opened;

    /// <inheritdoc/>
    /// <remarks>The status screen's weapons are drawn muzzle to the left.</remarks>
    public bool FacesLeft => true;

    /// <inheritdoc/>
    public SpriteAsset? Picture(string weaponKey)
    {
        if (string.IsNullOrEmpty(weaponKey))
        {
            return null;
        }

        if (!_read.TryGetValue(weaponKey, out SpriteAsset? asset))
        {
            asset = Read(StatusScreenRenderer.IconFor(weaponKey));
            _read[weaponKey] = asset;
        }

        return asset;
    }

    private SpriteAsset? Read(string name)
    {
        try
        {
            ReadOnlyMemory<byte>? bytes = name.StartsWith(RetailUiResources.BuiltInPrefix, StringComparison.OrdinalIgnoreCase)
                ? OpenIGI.Game.Multiplayer.Modes.BombKit.Read(name[RetailUiResources.BuiltInPrefix.Length..])
                : Archive()?.Entries.FirstOrDefault(e => e.Kind == IresEntryKind.Body && Path.GetFileName(e.Name).Equals(name, StringComparison.OrdinalIgnoreCase))?.Data;
            return bytes is { } data ? SpriteLoader.Load(data, name) : null;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or NotSupportedException or EngineFatalException)
        {
            return null;
        }
    }

    // The status archive, opened once; null where the game has none.
    private IresArchive? Archive()
    {
        if (!_opened)
        {
            _opened = true;
            try
            {
                _archive = files.Exists(StatusScreenLayout.Archive) ? files.ReadArchive(StatusScreenLayout.Archive) : null;
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or EngineFatalException)
            {
                _archive = null;
            }
        }

        return _archive;
    }
}
