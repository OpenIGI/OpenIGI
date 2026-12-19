using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <summary>Finds room for the fall around the guard's planted feet.</summary>
internal static class KnockOutFall
{
    // The guard's head finishes 1.5 m forward and 0.4 m to the right of the starting
    // pelvis. Allow for the top of the head and check both sides of the torso.
    internal static float Turn(Vector3d feet, float facing, WorldRayCast? cast)
    {
        if (cast is null)
        {
            return 0f;
        }

        Vector3d origin = feet + new Vector3d(0, 0, WorldUnits.FromMetres(0.45));
        for (int step = 0; step <= 6; step++)
        {
            float turn = step * (MathF.PI / 12f);
            if (Clear(facing + turn))
            {
                return turn;
            }

            if (step > 0 && Clear(facing - turn))
            {
                return -turn;
            }
        }

        return 0f;

        bool Clear(float angle)
        {
            Vector3f along = CloseCombatFrame.ToWorld(angle, new Vector3f(0.45f, 1.72f, 0f));
            Vector3d end = origin + new Vector3d(WorldUnits.FromMetres(along.X), WorldUnits.FromMetres(along.Y), 0);
            Vector3d side = new(WorldUnits.FromMetres(0.22 * SimMath.Cos(angle)), WorldUnits.FromMetres(0.22 * SimMath.Sin(angle)), 0);
            return !cast(origin, end, out _) && !cast(origin + side, end + side, out _) && !cast(origin - side, end - side, out _);
        }
    }

    // Start after contact, completing the turn as the knees settle. Rotate the shared
    // frame about the guard, so the clip, the live pose and the rest pose all agree.
    internal static float Progress(CloseCombatPhase phase, float progress)
    {
        float at = CloseCombatChoreography.Segment(CloseCombatMove.KnockOut, phase).At(progress);
        float t = Math.Clamp(((at * CloseCombatChoreography.KnockOutLastFrame) - 46f) / 17f, 0f, 1f);
        return t * t * (3f - (2f * t));
    }
}
