using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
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
    private const int SeenSomething = 26;

    // The bodies this guard has already come upon.
    private readonly HashSet<Igi2HumanSoldier> _foundBodies = [];

    private void LookForBodies(Igi2HumanSoldier soldier)
    {
        if (!GameplayCVars.BodyDiscovery.Value || !GuardBodySight.IsDue(World.LevelTick(), soldier.ActivateTaskId)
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
            GuardBodySight look = new(eye, at);
            if (!look.InCone(facing)
                || !sight.LineOfSight(eye, look.Target, Igi2HumanSoldier.SilentKillSightGroups, owner => ReferenceEquals(owner, soldier) || ReferenceEquals(owner, body), out _))
            {
                continue;
            }

            _foundBodies.Add(body);
            Receive(new Igi2AiEvent(SeenSomething, soldier.Team, 0, 0f, at, default, body));
        }
    }
}
