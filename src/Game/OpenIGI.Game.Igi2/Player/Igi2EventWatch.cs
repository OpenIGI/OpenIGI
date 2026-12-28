using OpenIGI.Engine.Events;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Events;
using OpenIGI.Game.Flow;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Igi2.Interaction;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.Player;

/// <summary>Reads I.G.I. 2's active bodies, alarm controls and map-computer objectives.</summary>
internal sealed class Igi2EventWatch : LevelEventWatch<Igi2HumanSoldierTask, ComputerObjective>
{
    private readonly Igi2TitlePlayer _player;
    private readonly Igi2AlarmControlTask[] _alarms;

    public Igi2EventWatch(Igi2TitlePlayer player, GameTask level, GameEvents events)
        : base(events)
    {
        _player = player;
        Level = level;
        _alarms = [.. level.Descendants().OfType<Igi2AlarmControlTask>()];
        CaptureInitialState();
    }

    protected override GameTask Level { get; }

    protected override float? PlayerDamage => _player.Human.Damage.Damage;

    protected override float RemainingHealth
    {
        get
        {
            Igi2HumanDamage health = _player.Human.Damage;
            return health.MaxDamage > 0f ? Math.Clamp(1f - (health.Damage / health.MaxDamage), 0f, 1f) : 0f;
        }
    }

    protected override bool PlayerDead => _player.StandIn?.IsDead ?? _player.Human.IsDead;

    protected override bool AlarmOn => Array.Exists(_alarms, static alarm => alarm.IsAlarm);

    protected override IReadOnlyList<ComputerObjective>? Objectives => _player.Computer?.Objectives?.Objectives;

    protected override (bool Dead, int Team) ReadSoldier(Igi2HumanSoldierTask soldier) =>
        (soldier.Body is { IsDead: true } || soldier.StandIn is { IsDead: true }, soldier.Team);

    protected override MissionObjectiveState StateOf(ComputerObjective objective) =>
        objective.IsFailed ? MissionObjectiveState.Failed
        : objective.IsComplete ? MissionObjectiveState.Complete
        : MissionObjectiveState.Incomplete;

    protected override string TextOf(ComputerObjective objective) =>
        _player.Strings?.Get(objective.TextResource) ?? objective.TextResource;
}
