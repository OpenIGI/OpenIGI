using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Igi2.Soldiers;

namespace OpenIGI.Game.Igi2.Ai.Runtime;

/// <content>
/// A guard who sees one of his side lying dead or out cold, within his sight and ahead of him, has seen something there
/// (<c>AIEVENT_SEENSOMETHING</c>): his squad grows suspicious and his script goes to look. Each body once. Not retail, whose guards
/// pass their dead by.
/// </content>
public sealed partial class Igi2HumanAi
{
    // How often a guard looks for bodies, in level ticks; how far he sees one, in world units; the half-angle of the look.
    private const int BodyCheckTicks = 10;
    private const double BodySightUnits = 15.0 * 4096.0;
    private const double BodySightCosine = 0.5;
    private const int SeenSomething = 26;

    // The bodies this guard has already come upon.
    private readonly HashSet<Igi2HumanSoldier> _foundBodies = [];

    private void LookForBodies(Igi2HumanSoldier soldier)
    {
        if (!GameplayCVars.BodyDiscovery.Value || (World.LevelTick() + soldier.ActivateTaskId) % BodyCheckTicks != 0
            || World.Detection is not { } sight)
        {
            return;
        }

        Vector3d eye = soldier.OriginalViewPosition;
        Matrix3f facing = soldier.Orientation;
        foreach (Igi2Human human in World.Humans)
        {
            if (human is not Igi2HumanSoldier { IsDead: true } body || body.Team != soldier.Team || _foundBodies.Contains(body))
            {
                continue;
            }

            Vector3d at = body.Position;
            double dx = at.X - eye.X, dy = at.Y - eye.Y;
            double distance = Math.Sqrt((dx * dx) + (dy * dy));
            if (distance > BodySightUnits || distance < 1.0)
            {
                continue;
            }

            // The body's own forward is its orientation's second column.
            double ahead = ((facing.M12 * dx) + (facing.M22 * dy)) / distance;
            Vector3d low = new(at.X, at.Y, at.Z + 1228.8);
            if (ahead < BodySightCosine
                || !sight.LineOfSight(eye, low, Igi2HumanSoldier.SilentKillSightGroups, owner => ReferenceEquals(owner, soldier) || ReferenceEquals(owner, body), out _))
            {
                continue;
            }

            _foundBodies.Add(body);
            Receive(new Igi2AiEvent(SeenSomething, soldier.Team, 0, 0f, at, default, body));
        }
    }
}
