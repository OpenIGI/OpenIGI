using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Player;

/// <summary>Stable identity and handling style of the item currently posed in the first-person rig.</summary>
public readonly record struct InspectableWeapon(string Id, WeaponCategory Category, bool CloseRig = false)
{
    /// <summary>Gets the uppercase model name without the script identifier prefix.</summary>
    public string ModelId
    {
        get
        {
            const string prefix = "WEAPON_ID_";
            string id = (Id ?? string.Empty).ToUpperInvariant();
            return id.StartsWith(prefix, StringComparison.Ordinal) ? id[prefix.Length..] : id;
        }
    }
}
