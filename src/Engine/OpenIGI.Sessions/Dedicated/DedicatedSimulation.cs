using System.Globalization;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Time;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Game.Player;
using OpenIGI.Game.Saves;
using OpenIGI.Game.World;
using OpenIGI.Host.Content;
using OpenIGI.Host.Multiplayer;

namespace OpenIGI.Host.Dedicated;

/// <summary>Schedules a dedicated game's ticks, map transitions and score holds on the server clock.</summary>
public sealed class DedicatedSimulation : IDisposable
{
    private readonly SimulationSession _game;
    private readonly HostedSession _network;
    private readonly IOpenIgiLogger _logger;
    private int? _pending;
    private int _failureTicks;
    private double? _nextAfter;
    private bool _disposed;
    private bool _started;
    private int _scheduled;
    private double? _origin;

    /// <summary>Gets the number of scheduled steps, including steps held for a client to become ready.</summary>
    public long ScheduledSteps { get; private set; }

    /// <summary>Gets whether a mission is active or queued, including a score hold.</summary>
    public bool HasMission => _started || _pending.HasValue;

    /// <summary>Associates a graphics-free session with the same authority that a listen server uses.</summary>
    public DedicatedSimulation(SimulationSession game, HostedSession network, IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(logger);
        _game = game;
        _network = network;
        _logger = logger;
        _game.Observer = network;
        GameplayFileRules rules = SessionContent.Rules(game.Package.GameplayFiles, game.Missions);
        network.Files ??= new HostSessionFiles(game.Resources.FileSystem, () => rules, withoutPins: false);
        PlayerCheatLock.Hold();
        SaveGameLock.Hold();
        PlayerCheatCVars.CheatsEnabled.Value = false;
    }

    /// <summary>Gets the missions in campaign order, with localized names when available.</summary>
    public IReadOnlyList<(int Id, string Name)> MissionList =>
        SessionContent.Maps(_game.Resources, _game.Missions, _game.Strings);

    /// <summary>Gets the installed missions with an authored multiplayer layout.</summary>
    public IReadOnlyList<(int Id, string Name)> ArenaMissionList => [.. MissionList.Where(m => HasArena(m.Id))];

    /// <summary>Returns whether the installation contains a layout for the given arena.</summary>
    public bool HasArena(int mission) => SessionContent.HasArena(_game.Resources.FileSystem, _game.Package.Title.Id, mission);

    /// <summary>Queues a level change for a safe point between ticks.</summary>
    public bool GoToMission(int id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!SessionContent.CanHost(_game.Resources, _game.Missions, id))
        {
            return false;
        }
        _pending = id;
        return true;
    }

    /// <summary>Applies queued travel and services networking even when no world update is due.</summary>
    /// <param name="seconds">Monotonic session time sampled before any potentially blocking work.</param>
    /// <param name="stepBudget">Remaining steps in a bounded run. Each call still respects the engine's catch-up limit.</param>
    public void Pump(double seconds, int stepBudget = GameClock.MaxCatchUpTicks)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentOutOfRangeException.ThrowIfNegative(stepBudget);
        ((IHostTickObserver)_network).Poll();
        if (_pending is { } id)
        {
            _pending = null;
            _started = false;
            Start(id);
            // The caller sampled time before loading the level. Start its clock on the next poll.
            _origin = null;
            _scheduled = 0;
            _started = true;
            return;
        }

        if (!_started)
        {
            return;
        }
        if (_nextAfter is { } until)
        {
            _network.Pump(_game.ReplicatedTitle);
            if (seconds >= until)
            {
                AdvanceCampaign();
            }
            return;
        }

        // Deadlines are absolute. No accumulated rounding error from adding 33 ms per tick.
        _origin ??= seconds;
        long elapsed = (long)Math.Truncate((seconds - _origin.Value) * 1000.0);
        int limit = Math.Min(GameClock.MaxCatchUpTicks, stepBudget);
        for (int burst = 0; burst < limit
            && elapsed > GameClock.Deadline(_scheduled, GameClock.DefaultTickRate); burst++)
        {
            _scheduled++;
            ScheduledSteps++;
            if (_network.HoldsLevel)
            {
                _network.Pump(_game.ReplicatedTitle);
                continue;
            }

            _game.Step();
            if (_game.Outcome == TitleMissionOutcome.Failed)
            {
                if (++_failureTicks > MissionDecision.FailureGraceTicks)
                {
                    _pending = _game.Mission!.Descriptor.Id;
                    break;
                }
            }
            else if (_game.Outcome == TitleMissionOutcome.Completed)
            {
                MissionDescriptor mission = _game.Mission!.Descriptor;
                if (SessionContent.CanHost(_game.Resources, _game.Missions, mission.NextMissionId))
                {
                    _game.Player?.MissionCompleted(mission.NextMissionId);
                }
                if (_game.Player?.ScoreSheet(mission.Id) is { } sheet && _network.AnnounceMissionScore(sheet) is { } score)
                {
                    _nextAfter = seconds + score.SecondsLeft;
                }
                else
                {
                    AdvanceCampaign();
                }
                break;
            }
            if (_pending.HasValue)
            {
                break;
            }
        }
    }

    private void AdvanceCampaign()
    {
        _nextAfter = null;
        MissionDescriptor level = _game.Mission!.Descriptor;
        if (!GoToMission(level.NextMissionId))
        {
            if (level.NextMissionId == MissionDescriptor.NextMissionUndefined)
            {
                _logger.Information("Mission", $"Campaign complete at mission {level.Id}.");
            }
            else
            {
                _logger.Warning("Mission", $"Cannot continue from mission {level.Id}. Mission {level.NextMissionId} is unavailable.");
            }
            _game.ReleaseMission();
            _started = false;
        }
    }

    private void Start(int id)
    {
        string map = id.ToString(CultureInfo.InvariantCulture);
        string title = _game.Package.Title.Id;
        if (!_game.Missions.TryGet(id, out MissionDescriptor? here) || here is null)
        {
            throw new InvalidOperationException($"Scheduled mission {id} is no longer available.");
        }
        _network.PrepareMap(_game.Package.Multiplayer, _game.Missions, here);
        _network.AnnounceGoing(map);
        if (_game.Missions.TryGet(here.NextMissionId, out MissionDescriptor? next) && next is not null
            && SessionContent.HasLevelScript(_game.Resources, next))
        {
            _network.Foresee(next.Id.ToString(CultureInfo.InvariantCulture));
        }

        _failureTicks = 0;
        _nextAfter = null;
        _network.Layout = null;
        _game.StartMission(id, _network.Mode, arenaPrepared: posts =>
        {
            _network.Layout = SessionContent.ArenaLayout(_game.Resources.FileSystem, title, map, _logger)
                ?? ArenaLevel.Generated(title, map, posts);
        });
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _game.Observer = null;
        PlayerCheatLock.Release();
        SaveGameLock.Release();
    }
}
