using System.Globalization;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.World;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;

namespace OpenIGI.Host.Multiplayer;

/// <summary>A player on the server as its operator sees it.</summary>
/// <param name="Slot">Its slot, which commands name it by as <c>#3</c>.</param>
/// <param name="Name">Its name.</param>
/// <param name="PlayerId">Its verified key's id, which bans follow.</param>
/// <param name="Ping">Its round trip, in milliseconds.</param>
/// <param name="Team">Its team, or -1.</param>
/// <param name="Kills">Its kills.</param>
/// <param name="Deaths">Its deaths.</param>
/// <param name="AddressId">What the machine it plays from is banned by, or empty for a line with no address of its own.</param>
public readonly record struct ServerPlayer(int Slot, string Name, string PlayerId, int Ping, int Team, int Kills, int Deaths, string AddressId = "");

/// <content>What a server's operator does: the mode played next, the map's end, the players and their removal.</content>
public sealed partial class HostedSession
{
    // The mode played: the one asked for, or the one the operator put in since.
    private string _mode;
    private MultiplayerProfile? _profile;
    private IMissionCatalogue<MissionDescriptor>? _missions;
    private bool _rotatesMaps;
    private Func<int, string?, string?>? _changeMap;

    /// <summary>Gets or sets what says whether a player's key is banned, and why; set before the level is up.</summary>
    public Func<string, string?>? Banned { get; set; }

    /// <summary>Gets or sets what answers the remote console (slot, password, command); set before the level is up.</summary>
    public Func<int, string, string, IReadOnlyList<string>>? Rcon { get; set; }

    /// <summary>Gets or sets a value indicating whether the server goes on to other maps, so a decided match ends its map rather than playing again.</summary>
    public bool RotatesMaps
    {
        get => _rotatesMaps;
        set
        {
            _rotatesMaps = value;
            if (_session?.Mode is { } mode)
            {
                mode.PlaysAgain = !value;
            }
        }
    }

    /// <summary>Gets a value indicating whether the host's own player plays too: a listen server rather than a dedicated one.</summary>
    public bool IncludesHost => _options.IncludesHost;

    /// <inheritdoc/>
    public bool Unattended => !_options.IncludesHost;

    /// <summary>Gets or sets what changes the map a players' vote carried (<see cref="ServerSession.ChangeMap"/>).</summary>
    public Func<int, string?, string?>? ChangeMap
    {
        get => _changeMap;
        set
        {
            _changeMap = value;
            if (_session is { } session)
            {
                session.ChangeMap = value;
            }
        }
    }

    /// <summary>Gets or sets how long a joined player may stand idle before it is put off, in seconds; 0 never.</summary>
    public double IdleKickSeconds { get; set; }

    /// <summary>Gets a value indicating whether the match on this map is over and the next map is due.</summary>
    public bool IsMapOver => _session?.Mode.IsMapOver == true;

    /// <summary>Gets a value indicating whether the match is decided and its card is up: the time to vote the next map.</summary>
    public bool IsMatchDecided => _session?.Mode.Flow.Phase == MatchPhase.Intermission;

    /// <summary>Offers the players the next map to vote for (<see cref="ServerSession.OfferMaps"/>).</summary>
    /// <param name="choices">The maps.</param>
    public void OfferMaps(IReadOnlyList<MapChoice> choices) => _session?.OfferMaps(choices);

    /// <summary>Takes the map the players picked (<see cref="ServerSession.TakeChosenMap"/>).</summary>
    /// <returns>The map, or <see langword="null"/>.</returns>
    public MapChoice? TakeChosenMap() => _session?.TakeChosenMap();

    /// <summary>Gets the map played.</summary>
    public string Map => _session?.Map ?? _options.Map;

    /// <summary>Gets the server's name.</summary>
    public string Name => _options.Name;

    /// <summary>Gets the most players it takes.</summary>
    public int MaxPlayers => _options.MaxPlayers;

    /// <summary>Gets the players on the server.</summary>
    public IReadOnlyList<ServerPlayer> ServerPlayers
    {
        get
        {
            if (_session is not { } session)
            {
                return [];
            }

            List<ServerPlayer> players = [];
            foreach (int slot in session.Clients)
            {
                MatchPlayer? standing = session.Match.Players.GetValueOrDefault(slot);
                players.Add(new ServerPlayer(
                    slot,
                    session.NameOf(slot) ?? "?",
                    session.PlayerIdOf(slot) ?? string.Empty,
                    session.PingOf(slot),
                    standing?.Team ?? -1,
                    standing?.Kills ?? 0,
                    standing?.Deaths ?? 0,
                    session.AddressIdOf(slot) ?? string.Empty));
            }

            return players;
        }
    }

    /// <summary>Applies this map's rules before building its world and exposes them to later map votes.</summary>
    /// <param name="profile">The active game's multiplayer choices.</param>
    /// <param name="missions">The active installation's maps.</param>
    /// <param name="map">The map about to be played.</param>
    public void PrepareMap(MultiplayerProfile profile, IMissionCatalogue<MissionDescriptor> missions, MissionDescriptor map)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(missions);
        ArgumentNullException.ThrowIfNull(map);
        _profile = profile;
        _missions = missions;
        if (profile.ResolveMode(map, _mode) is { } mode)
        {
            _mode = mode;
        }
        else
        {
            string fallback = profile.ResolveMode(map, null)!;
            _logger.Warning(LogCategory, $"Mission {map.Id} cannot play {_mode}. Using {fallback}.");
            _mode = fallback;
        }
    }

    /// <summary>Puts the mode played from the next map on: the operator's <c>mode</c>, or the rotation's next entry.</summary>
    /// <param name="mode">The mode's id.</param>
    /// <returns><see langword="true"/> when it is a mode this server plays.</returns>
    public bool UseMode(string mode)
    {
        if (!int.TryParse(Map, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id)
            || ResolveMode(id, mode) is not { } valid)
        {
            return false;
        }

        _mode = valid;
        return true;
    }

    internal string? ResolveMode(int mission, string? mode)
    {
        string requested = string.IsNullOrEmpty(mode) ? _mode : mode;
        if (_profile is null || _missions is null)
        {
            return MatchModes.Named(requested);
        }

        return _missions.TryGet(mission, out MissionDescriptor? map) && map is not null
            ? _profile.ResolveMode(map, requested)
            : null;
    }

    /// <summary>Queues a map change without changing the current mode when either argument is rejected.</summary>
    /// <param name="mission">The map the players or operator chose.</param>
    /// <param name="mode">The requested mode, or null to leave it unchanged.</param>
    /// <param name="schedule">Accepts an available map for the next update boundary.</param>
    /// <returns>The reason for rejection, or null on success.</returns>
    public string? ScheduleMap(int mission, string? mode, Func<int, bool> schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        string? next = ResolveMode(mission, mode);
        if (next is null)
        {
            return $"Mission {mission} is unavailable or cannot play mode '{mode ?? _mode}'.";
        }

        if (!schedule(mission))
        {
            return $"This game has no mission {mission}.";
        }

        _mode = next;
        return null;
    }

    /// <summary>Checks whether the existing world was prepared for the requested match.</summary>
    /// <param name="mission">The selected mission.</param>
    /// <param name="mode">The selected mode, or the pending mode when omitted.</param>
    /// <returns>Whether a new match can reuse this world's story tasks, soldiers and spawn layout.</returns>
    public bool CanReplayMap(int mission, string? mode) =>
        _session is { } session && mission.ToString(CultureInfo.InvariantCulture) == session.Map
        && ResolveMode(mission, mode) == session.Mode.Id;

    /// <summary>Restarts the active map with the rules it was prepared for, dropping a pending mode change.</summary>
    public void ReplayCurrentMap()
    {
        if (_session is { } session)
        {
            _mode = session.Mode.Id;
            PlayAgain();
        }
    }

    /// <summary>Starts the match over on the map played, under the mode put in (<see cref="UseMode"/>), without loading it again.</summary>
    public void PlayAgain()
    {
        if (_session is { } session && _world is { } world)
        {
            session.RestartMode(NewMode(world));
        }
    }

    /// <summary>Decides the match now (<see cref="ServerSession.EndMatch"/>).</summary>
    public void EndMatch() => _session?.EndMatch();

    /// <summary>Lists every player as an admin's <c>where</c> does.</summary>
    /// <returns>A line each.</returns>
    public IReadOnlyList<string> Where() => _session?.Where() ?? [];

    /// <summary>Puts one player a few metres in front of another, facing it.</summary>
    /// <param name="who">The player moved, by name.</param>
    /// <param name="to">The player it is put before, by name.</param>
    /// <param name="metres">How far in front.</param>
    /// <returns>What happened.</returns>
    public string Teleport(string who, string to, double metres) => _session?.Teleport(who, to, metres) ?? "No match is being played.";

    /// <summary>Puts a player out, telling it why.</summary>
    /// <param name="slot">Its slot.</param>
    /// <param name="reason">What it is told.</param>
    /// <returns><see langword="true"/> when there was such a player.</returns>
    public bool Remove(int slot, string reason)
    {
        if (_session is not { } session || session.NameOf(slot) is not { } name)
        {
            return false;
        }

        _logger.Information(LogCategory, $"{name} was removed: {reason}.");
        session.Remove(slot, reason);
        return true;
    }

    /// <inheritdoc/>
    public void Poll() => _session?.Poll(_clock.Elapsed.TotalSeconds);

    // The mode the session plays on a level now up, made for its world; a server with a rotation ends the map with the match.
    private IGameMode NewMode(IReplicatedWorld world)
    {
        IGameMode mode = GameModes.For(_mode, world, _tickRate);
        mode.PlaysAgain = !RotatesMaps;
        return mode;
    }
}
