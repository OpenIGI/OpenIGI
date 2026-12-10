using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>What kind of noise the soldiers are told of. <b>Not retail.</b></summary>
public enum GuardNoiseKind
{
    /// <summary>A shot fired.</summary>
    Gunshot,

    /// <summary>A footstep of the player's.</summary>
    Footstep,

    /// <summary>A round striking the ground or something on it.</summary>
    Impact,
}

/// <summary>A noise about to be broadcast to the soldiers. <b>Not retail.</b></summary>
/// <param name="Kind">What kind.</param>
/// <param name="At">Where, in world units.</param>
/// <param name="Radius">How far the game would have it carry, in world units.</param>
/// <param name="FromPlayer">Whether the player made it.</param>
/// <param name="Crouched">For a footstep, whether the walker is crouched.</param>
public readonly record struct GuardNoise(GuardNoiseKind Kind, Vector3d At, double Radius, bool FromPlayer, bool Crouched = false);

/// <summary>
/// Decides how far a noise carries before the soldiers are told of it (<see cref="SoldierSimulation.NoiseShaper"/>): the
/// remaster's hearing model in place of the original's figures. Nothing shapes them unless one is set. <b>Not retail.</b>
/// </summary>
public interface IGuardNoiseShaper
{
    /// <summary>Gets how far a noise carries.</summary>
    /// <param name="noise">The noise.</param>
    /// <returns>The radius, in world units; zero or less for a noise nobody hears.</returns>
    double Radius(in GuardNoise noise);
}
