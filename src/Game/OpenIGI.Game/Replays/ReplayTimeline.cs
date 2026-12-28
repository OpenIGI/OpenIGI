using OpenIGI.Engine.Events;
using OpenIGI.Game.Events;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Replays;

/// <summary>Input and event timing shared by a replay viewer, editor playtest and offline verification.</summary>
public static class ReplayTimeline
{
    /// <summary>Forwards the game's objective, kill and alarm events into the current ghost track.</summary>
    public static void Listen(GameEvents events, Action<GhostEventKind, int> record)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(record);
        events.Subscribe((in ObjectiveChanged changed) =>
        {
            if (changed.State == MissionObjectiveState.Complete)
            {
                record(GhostEventKind.Objective, changed.Slot);
            }
        });
        events.Subscribe((in HumanKilled killed) => record(GhostEventKind.Kill, killed.Team));
        events.Subscribe((in AlarmChanged alarm) => record(GhostEventKind.Alarm, alarm.On ? 1 : 0));
    }

    /// <summary>Delivers the cutscene skip edge and its held state before the tick's task update.</summary>
    public static bool BreakAt(InputTape tape, int tick, MissionState world)
    {
        ArgumentNullException.ThrowIfNull(tape);
        ArgumentNullException.ThrowIfNull(world);
        if (!tape.BreaksAt(tick))
        {
            return false;
        }
        bool edge = !tape.BreaksAt(tick - 1);
        if (edge)
        {
            world.Progress?.ClearCutsceneMessages();
        }
        world.Scenes?.RequestBreak();
        return edge;
    }
}
