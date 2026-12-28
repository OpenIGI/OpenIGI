using OpenIGI.Engine.Events;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Events;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.World;

/// <summary>Reads Project I.G.I.'s player, task death latches, alarm registry and localized mission objectives.</summary>
internal sealed class Igi1EventWatch : LevelEventWatch<HumanSoldierTask, MissionObjective>
{
    private readonly MissionWorld _mission;

    public Igi1EventWatch(MissionWorld mission, GameEvents events)
        : base(events)
    {
        _mission = mission;
        CaptureInitialState();
    }

    protected override GameTask? Level => _mission.LevelRoot;

    protected override float? PlayerDamage => _mission.PlayerLife.Health?.Damage;

    protected override float RemainingHealth => _mission.PlayerLife.Health.RemainingFraction;

    protected override bool PlayerDead => _mission.IsPlayerDead;

    protected override bool AlarmOn => _mission.Soldiers?.AnyAlarmOn ?? false;

    protected override IReadOnlyList<MissionObjective>? Objectives => _mission.Objectives?.Objectives;

    // The task's death latch also covers a soldier driven by a mod.
    protected override (bool Dead, int Team) ReadSoldier(HumanSoldierTask soldier) => (soldier.IsDead, soldier.Team);

    protected override MissionObjectiveState StateOf(MissionObjective objective) => objective.State;

    protected override string TextOf(MissionObjective objective) => objective.Text;
}
