using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Weapons;

namespace OpenIGI.Presentation.Igi1;

public sealed partial class SoldierRenderer
{
    /// <inheritdoc/>
    public void RoundTravelled(Vector3d origin, Vector3d target, double stopDistance, GameTask? shooter) =>
        _sim.RoundTravelled(origin, target, stopDistance, shooter);

    /// <inheritdoc/>
    public void RoundTravelled(Vector3d origin, Vector3d target, double stopDistance, GameTask? shooter,
        WeaponCategory category, int bulletsPerRound) =>
        _sim.RoundTravelled(origin, target, stopDistance, shooter, category, bulletsPerRound);

    /// <inheritdoc/>
    public bool TryCorpseCentre(SoldierView view, out Vector3d centre) => _sim.TryCorpseCentre(view, out centre);
}
