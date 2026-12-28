using OpenIGI.Engine.Events;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Events;

/// <summary>Observes the changes a completed level tick exposes to mods.</summary>
/// <typeparam name="TSoldier">The title's soldier task.</typeparam>
/// <typeparam name="TObjective">A row in the title's current objective list.</typeparam>
/// <remarks>
/// Each mission owns a watch. The title reads its own state while the watch tracks transitions and dispatches
/// them in order. A task may live again after death, and two different tasks can share a script ID.
/// </remarks>
public abstract class LevelEventWatch<TSoldier, TObjective>
    where TSoldier : GameTask
{
    private readonly GameEvents _events;
    private readonly HashSet<TSoldier> _dead = new(ReferenceEqualityComparer.Instance);
    private readonly List<MissionObjectiveState> _objectives = [];
    private float _damage;
    private bool _playerDead;
    private bool _alarm;
    private int _ticks;

    /// <summary>Creates a watch. Call <see cref="CaptureInitialState"/> once the level is available.</summary>
    /// <param name="events">The mission's event bus.</param>
    protected LevelEventWatch(GameEvents events)
    {
        ArgumentNullException.ThrowIfNull(events);
        _events = events;
    }

    /// <summary>Gets the root of the current level's task tree.</summary>
    protected abstract GameTask? Level { get; }

    /// <summary>Gets accumulated damage, or null while the player has no health record.</summary>
    protected abstract float? PlayerDamage { get; }

    /// <summary>Gets the health fraction for a damage notification.</summary>
    protected abstract float RemainingHealth { get; }

    /// <summary>Gets whether the player is dead.</summary>
    protected abstract bool PlayerDead { get; }

    /// <summary>Gets whether any alarm is active.</summary>
    protected abstract bool AlarmOn { get; }

    /// <summary>Gets the objectives in the order reported by the title.</summary>
    protected abstract IReadOnlyList<TObjective>? Objectives { get; }

    /// <summary>Reads a soldier's death latch and side.</summary>
    /// <param name="soldier">The task as it stands in the level.</param>
    /// <returns>Whether it has died and which team it belongs to.</returns>
    protected abstract (bool Dead, int Team) ReadSoldier(TSoldier soldier);

    /// <summary>Reads an objective's current state.</summary>
    /// <param name="objective">The objective to observe.</param>
    /// <returns>The objective's state.</returns>
    protected abstract MissionObjectiveState StateOf(TObjective objective);

    /// <summary>Resolves an objective's text only when a subscriber needs it.</summary>
    /// <param name="objective">The objective that changed.</param>
    /// <returns>Its text in the player's language.</returns>
    protected abstract string TextOf(TObjective objective);

    /// <summary>Records the level's initial state so that an already dead soldier or a sounding alarm raises no event.</summary>
    protected void CaptureInitialState()
    {
        _damage = PlayerDamage ?? 0f;
        _playerDead = PlayerDead;
        _alarm = AlarmOn;
        if (Level is { } level)
        {
            foreach (GameTask task in level.Descendants())
            {
                if (task is TSoldier soldier && ReadSoldier(soldier).Dead)
                {
                    _dead.Add(soldier);
                }
            }
        }
    }

    /// <summary>Raises the changes for one completed simulation tick, with <see cref="LevelTicked"/> last.</summary>
    public void Observe()
    {
        _ticks++;
        ObservePlayer();
        ObserveSoldiers();
        bool alarm = AlarmOn;
        if (alarm != _alarm && _events.IsHeard<AlarmChanged>())
        {
            _events.Raise(new AlarmChanged(alarm));
        }

        _alarm = alarm;
        ObserveObjectives();
        if (_events.IsHeard<LevelTicked>())
        {
            _events.Raise(new LevelTicked(_ticks));
        }
    }

    private void ObservePlayer()
    {
        if (PlayerDamage is { } damage)
        {
            if (damage > _damage && _events.IsHeard<PlayerDamaged>())
            {
                _events.Raise(new PlayerDamaged(damage - _damage, RemainingHealth));
            }

            _damage = damage;
        }

        bool dead = PlayerDead;
        if (dead && !_playerDead && _events.IsHeard<PlayerKilled>())
        {
            _events.Raise(new PlayerKilled());
        }

        _playerDead = dead;
    }

    private void ObserveSoldiers()
    {
        if (!_events.IsHeard<HumanKilled>() || Level is not { } level)
        {
            return;
        }

        foreach (GameTask task in level.Descendants())
        {
            if (task is not TSoldier soldier)
            {
                continue;
            }

            (bool dead, int team) = ReadSoldier(soldier);
            if (!dead)
            {
                _dead.Remove(soldier);
            }
            else if (_dead.Add(soldier))
            {
                _events.Raise(new HumanKilled(soldier.Id, team));
            }
        }
    }

    private void ObserveObjectives()
    {
        if (Objectives is not { } objectives)
        {
            return;
        }

        for (int slot = 0; slot < objectives.Count; slot++)
        {
            TObjective objective = objectives[slot];
            MissionObjectiveState state = StateOf(objective);
            if (slot >= _objectives.Count)
            {
                _objectives.Add(state);
            }
            else if (state != _objectives[slot])
            {
                _objectives[slot] = state;
                if (_events.IsHeard<ObjectiveChanged>())
                {
                    _events.Raise(new ObjectiveChanged(slot, state, TextOf(objective)));
                }
            }
        }
    }
}
