using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat;

/// <summary>
/// The attacker's frame a move is laid out in: forward +Y, right +X, turned to a facing as a soldier's body is drawn turned, so
/// forward is <c>(-sin f, cos f)</c>.
/// </summary>
/// <remarks>
/// A body is drawn by the transpose of its facing's rotation (<c>where + R^T . p</c>), so a point of the move must be stood in the
/// world the same way, not by the rotation itself, which turns the other way and agrees only at a facing of nought.
/// </remarks>
public static class CloseCombatFrame
{
    /// <summary>Stands a point of the attacker's frame in the world's axes.</summary>
    /// <param name="facing">The attacker's facing, in radians.</param>
    /// <param name="local">The point, in the attacker's frame.</param>
    /// <returns>The same offset in the world's axes.</returns>
    public static Vector3f ToWorld(float facing, Vector3f local)
    {
        float c = SimMathF.Cos(facing), s = SimMathF.Sin(facing);
        return new Vector3f((local.X * c) - (local.Y * s), (local.X * s) + (local.Y * c), local.Z);
    }

    /// <summary>Takes an offset in the world's axes into the attacker's frame: the inverse of <see cref="ToWorld"/>.</summary>
    /// <param name="facing">The attacker's facing, in radians.</param>
    /// <param name="world">The offset, in the world's axes.</param>
    /// <returns>The offset in the attacker's frame.</returns>
    public static Vector3f ToLocal(float facing, Vector3f world)
    {
        float c = SimMathF.Cos(facing), s = SimMathF.Sin(facing);
        return new Vector3f((world.X * c) + (world.Y * s), (-world.X * s) + (world.Y * c), world.Z);
    }
}
