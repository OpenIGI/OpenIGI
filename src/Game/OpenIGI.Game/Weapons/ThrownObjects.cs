using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Weapons;

/// <summary>A small object in flight: an empty magazine thrown to draw a guard.</summary>
/// <param name="Position">Where it is, in world units.</param>
/// <param name="Velocity">How far it moves a tick, in world units.</param>
/// <param name="Ticks">How long it has flown.</param>
public readonly record struct ThrownObject(Vector3d Position, Vector3f Velocity, int Ticks);

/// <summary>
/// Things the player throws that do nothing but land and make a noise: the modern AI's distraction. Each flies under the
/// grenade's gravity until it first strikes something, and stops there with a thud. <b>Not retail.</b>
/// </summary>
public sealed class ThrownObjects
{
    /// <summary>The most in flight at once.</summary>
    public const int MaximumLive = 4;

    /// <summary>The longest an object flies before it is given up as lost: four seconds.</summary>
    public const int MaximumFlightTicks = 120;

    /// <summary>How fast a magazine leaves the hand: twelve metres a second, in world units a tick.</summary>
    public const float ThrowSpeedPerTick = 12f * 4096f / 30f;

    private readonly List<ThrownObject> _live = [];
    private readonly List<Vector3d> _landed = [];

    /// <summary>Gets what is in flight.</summary>
    public IReadOnlyList<ThrownObject> Live => _live;

    /// <summary>Gets where things landed on the last tick.</summary>
    public IReadOnlyList<Vector3d> Landed => _landed;

    /// <summary>Throws something.</summary>
    /// <param name="origin">Where it leaves the hand, in world units.</param>
    /// <param name="velocity">How far it moves its first tick, in world units.</param>
    /// <returns>Whether it was thrown: false with <see cref="MaximumLive"/> already in flight.</returns>
    public bool Throw(Vector3d origin, Vector3f velocity)
    {
        if (_live.Count >= MaximumLive)
        {
            return false;
        }

        _live.Add(new ThrownObject(origin, velocity, 0));
        return true;
    }

    /// <summary>Moves everything in flight a tick; what strikes something lands there.</summary>
    /// <param name="walls">The world's solid geometry, or <see langword="null"/> for none (it then flies until lost).</param>
    public void Tick(WorldRayCast? walls)
    {
        _landed.Clear();
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            ThrownObject thrown = _live[i];
            Vector3f velocity = new(thrown.Velocity.X, thrown.Velocity.Y, thrown.Velocity.Z - GrenadePhysics.GravityPerTick);
            Vector3d next = new(thrown.Position.X + velocity.X, thrown.Position.Y + velocity.Y, thrown.Position.Z + velocity.Z);
            if (walls is not null && walls(thrown.Position, next, out WorldRayHit hit))
            {
                _landed.Add(hit.Position);
                _live.RemoveAt(i);
                continue;
            }

            if (thrown.Ticks + 1 >= MaximumFlightTicks)
            {
                _live.RemoveAt(i);
                continue;
            }

            _live[i] = new ThrownObject(next, velocity, thrown.Ticks + 1);
        }
    }
}
