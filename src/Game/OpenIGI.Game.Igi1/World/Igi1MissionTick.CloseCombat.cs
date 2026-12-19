using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.World;

/// <summary>The mission's own player in a move from behind: its body posed in the move's clip, framed by the orbit.</summary>
public sealed partial class Igi1MissionTick
{
    // How far round from behind the attacker the orbit starts, in radians.
    private const float SideOn = 1.22f;

    // The own player's body in its move or its drag.
    private readonly CloseCombatBodyClip _ownCloseCombat = new();

    /// <summary>Poses the own player's body in its move or drag, and frames a move, the way an interaction is framed (camera mode 3).</summary>
    private void TickCloseCombatView()
    {
        // Handed back with the climbing body, below, once the move or the drag is over.
        if (mission.Player is not { HasCloseCombatBody: true } player)
        {
            return;
        }

        if (mission.SoldierPresenter is { } soldiers)
        {
            _ownCloseCombat.Tick(player, new PresentedLadderBody(soldiers));
        }

        if (!player.IsInCloseCombat)
        {
            return;
        }

        Vector3d focus = player.Body.Position;
        float heading = player.CloseCombatFacing + SideOn;
        WorldRayCast? cameraCast = host.IsInteractionViewActive ? null : mission.Solids?.Caster();
        if (player.CloseCombat is { Clock: { } clock, Victim: { } victim } && CloseCombatChoreography.IsPairedTake(clock.Move))
        {
            // Leave headroom for the raised arm, easing down with the collapse.
            Vector3d middle = Vector3d.Lerp(focus, victim.Position, 0.5);
            float t = clock.Phase != CloseCombatPhase.Release ? 0f
                : clock.Move.IsGarrote() ? Math.Clamp((clock.Progress - 0.42f) / 0.52f, 0f, 1f)
                : Math.Min(1f, 2f * clock.Progress);
            double height = 1.05 - (.28 * t * t * (3f - (2f * t)));
            focus = new Vector3d(middle.X, middle.Y, focus.Z + WorldUnits.FromMetres(height) - PlayerBody.StandingEyeOverOrigin);
            heading = PairedHeading(focus, victim.Facing, cameraCast, clock.Move.IsGarrote() ? victim.Position : null);
        }

        if (!host.IsInteractionViewActive)
        {
            host.BeginInteractionView(focus, heading, cameraCast);
        }
        else
        {
            host.FollowInteractionView(focus);
        }

        host.TickInteractionView();
    }

    // Choose once on entry so a nearby wall cannot force a close-up or a mid-move camera flip.
    private static float PairedHeading(Vector3d focus, float facing, WorldRayCast? walls, Vector3d? approachEnd)
    {
        const float Profile = MathF.PI / 2f;
        float best = facing + Profile;
        if (walls is null)
        {
            return best;
        }

        Vector3d look = focus + new Vector3d(0, 0, PlayerBody.StandingEyeOverOrigin);
        // The midpoint advances by up to a metre on the lunge. A clear view of
        // the first frame can put the eye beyond a corner by the time it lands.
        Vector3d end = approachEnd is { } at ? new Vector3d(at.X, at.Y, look.Z) : look;
        double clearance = 0;
        ReadOnlySpan<float> angles = [Profile, SideOn, -Profile, -SideOn];
        foreach (float offset in angles)
        {
            float heading = facing + offset;
            Vector3d back = new Vector3d(SimMath.Sin(heading), -SimMath.Cos(heading), 0) * HumanOrbitCamera.TargetDistanceInUnits;
            double free = HumanOrbitCamera.TargetDistanceInUnits;
            int samples = approachEnd.HasValue ? 3 : 1;
            for (int i = 0; i < samples; i++)
            {
                Vector3d from = Vector3d.Lerp(look, end, i * 0.5);
                if (walls(from, from + back, out WorldRayHit hit))
                {
                    free = Math.Min(free, hit.Distance);
                }
            }

            if (free >= HumanOrbitCamera.TargetDistanceInUnits)
            {
                return heading;
            }

            if (free > clearance)
            {
                best = heading;
                clearance = free;
            }
        }

        return best;
    }
}
