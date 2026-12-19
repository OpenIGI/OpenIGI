using OpenIGI.Game.Weapons;

namespace OpenIGI.Game.Player;

/// <summary>Stable identity and handling style of the item currently posed in the first-person rig.</summary>
public readonly record struct InspectableWeapon(string Id, WeaponCategory Category, bool CloseRig = false);
