using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>Optional visual feedback for a roster. All state changes are performed by its simulation.</summary>
internal interface ISoldierEffects
{
    bool MarkWound(SoldierView view, Vector3d position, Vector3f direction);

    void ArmVehicleGuns(LoadedMission mission, IEnumerable<string> weaponModels, Func<IEnumerable<VehicleGunVisual>> guns);

    void UseGhostWeapons(WeaponTypeRegistry? weapons);

    void HidePartnerBodies(bool hidden);
}
