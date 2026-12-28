using OpenIGI.Core.Diagnostics;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Net.Rooms;

namespace OpenIGI.Host;

/// <summary>Co-op through rooms, from the menu.</summary>
public sealed partial class GameHost
{
    private CoopRooms? _coop;
    private MultiplayerLifetime? _multiplayer;
    private bool _ownsMultiplayer;

    /// <summary>Attaches the application's active connection before loading title resources.</summary>
    /// <param name="lifetime">Owned and disposed by the application, including across renderer changes.</param>
    public void AttachMultiplayer(MultiplayerLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(lifetime);
        if (_frames is not null || _multiplayer is not null)
        {
            throw new InvalidOperationException("Attach the multiplayer lifetime once before starting the game.");
        }

        _multiplayer = lifetime;
        TickObserver = lifetime.Session;
    }

    private MultiplayerLifetime RoomLifetime()
    {
        if (_multiplayer is null)
        {
            _multiplayer = new MultiplayerLifetime();
            _ownsMultiplayer = true;
        }

        return _multiplayer;
    }

    private void ReleaseMultiplayer()
    {
        TickObserver = null;
        _coop?.Dispose();
        _coop = null;
        if (_ownsMultiplayer)
        {
            _multiplayer?.Dispose();
            _ownsMultiplayer = false;
        }

        _multiplayer = null;
    }

    /// <summary>Gets or sets what makes this build's WebRTC connections, or <see langword="null"/> where it has none.</summary>
    /// <remarks>
    /// Set by the composition root before <see cref="Start"/>: the desktop's libdatachannel where it is built, the page's
    /// own in the browser. Without it the menu's co-op section says rooms aren't available here.
    /// </remarks>
    public IRtcPeerFactory? RoomPeers { get; set; }

    /// <summary>Gets or sets what opens a UDP socket on a port (0 for any), or <see langword="null"/> where this build has no UDP.</summary>
    /// <remarks>
    /// Set by the composition root before <see cref="Start"/>: with it the menu's server list asks servers on this network and
    /// dedicated servers after directly, and joins them by address.
    /// </remarks>
    public Func<int, Net.INetTransport>? OpenUdp { get; set; }

    /// <summary>Gets a value indicating whether this game is in a multiplayer session, or on its way into a room.</summary>
    /// <remarks>
    /// Asked by a browser page whose tab is hidden: it gets no animation frames then, and a game in a session must go on being
    /// stepped -- a host that stopped would stop everyone's game and catch the whole of its time away up on its return, and a
    /// joiner that stopped would be dropped. However the session began: from the command line, or from the menu's rooms.
    /// </remarks>
    public bool InSession =>
        TickObserver is not null || _coop?.Status.Phase is Frontend.CoopPhase.Connecting or Frontend.CoopPhase.Playing;

    /// <summary>Gets or sets the Discord Activity this game runs in, or <see langword="null"/>: the room the menu hosts is then its.</summary>
    /// <remarks>Set by the browser build's composition root, from <c>-instance</c>, before <see cref="Start"/>.</remarks>
    public string? DiscordInstance { get; set; }

    // Into a mission from over a played one -- a restart, or a co-op client following its server -- behind the same going-in
    // sequence: the frozen level under the menu is the picture held, the menu leaves, and the place comes back as asked.
    private void GoIntoMission(FrameLoopState state, int missionId)
    {
        if (_loadSequence.IsActive)
        {
            return;
        }

        void Go()
        {
            state.Shell?.ClosePauseMenu();
            _menuFlow.MenuMode = false;
            _menuFlow.PauseMenu = false;
            StartMission(missionId);
            _window.CursorVisible = false;
        }

        // The departure's picture is taken where the menu is drawn, so only from the menu: a player already in a mission --
        // following its host on to the next -- goes in as the host itself did, or the load would wait on a picture never
        // taken, under a card still naming the mission it left.
        if (CinematicLoadAvailable && _menuFlow.MenuMode)
        {
            BeginCinematicLoad(missionId, Go);
        }
        else if (_menuFlow.MenuMode)
        {
            Go();
        }
        else
        {
            // Once its files are there: a browser fetches the next level's as it is first wanted.
            StartMissionWhenReadable(missionId);
        }
    }

    // Whether the page saying a co-op client's room is gone has been opened, so it is opened once.
    private bool _roomClosedShown;

    // Where the server last went, until this client has gone there too: one told it during another load waits for that to
    // finish rather than being lost, and only the latest is kept.
    private int? _followInto;

    // A co-op client goes where its server goes: on to the next mission, or into the same one again; and is told, over its
    // mission, when the room is gone.
    private void FollowSession(FrameLoopState state)
    {
        if (TickObserver is not ISessionFollower follower)
        {
            _roomClosedShown = false;
            _followInto = null;
            return;
        }

        if (follower.Ended is { } reason)
        {
            if (!_roomClosedShown && _session.Mission is not null && state.Shell is { } shell)
            {
                _roomClosedShown = true;
                _logger.Information("Coop", $"The room is gone ({reason}); opening the room-closed page.");
                string? code = follower.RoomCode;
                OpenOverMission(shell, page => page.OpenRoomClosed(reason, code));
            }

            return;
        }

        // The server's shared files went in: the game's tables are read again at this frame's end, and the level gone to after.
        if (follower.TakeTablesReload())
        {
            _logger.Information("Coop", "The server's shared files are in; the game's tables are read again before its level.");
            ReloadTitleTables();
            return;
        }

        if (follower.TakeTravel() is { } map
            && int.TryParse(map, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int missionId))
        {
            _followInto = missionId;
        }

        if (_followInto is { } into && !_loadSequence.IsActive)
        {
            _followInto = null;
            _logger.Information("Coop", $"Following the room's host into mission {into}.");
            GoIntoMission(state, into);
        }
    }

    // Made once, before the shell that offers it.
    private CoopRooms? CreateCoop() => RoomPeers is { } peers
        ? new CoopRooms(
            RoomLifetime(),
            peers,
            () => _simulation,
            PlayerName,
            () => _configuration.Active?.Difficulty ?? 1,
            () => Game.Multiplayer.MultiplayerProtocol.ContentFingerprint(_titleRuntime.Title.Id, _titleRuntime.Mods.Select(m => $"{m.Id}@{m.Version}")),
            observer => TickObserver = observer,
            PreviewLook,
            TurnLook,
            BuildVersion,
            _logger)
        {
            OpenUdp = OpenUdp,
            Instance = DiscordInstance,
            Avatar = () => Game.Multiplayer.DiscordAvatar.Reference(_account is { IsSignedIn: true } signedIn ? signedIn.Account?.Avatar : null),
            ReloadTables = ReloadTitleTables,
            NewFileSync = NewSessionFileSync,
            MapFilesInPlace = MapFilesInPlace,
            Arenas = HasArena,
            GamePath = () => _gamePath,
            BookPath = OpenUdp is null ? null : Core.Configuration.SettingsPaths.GetFilePath("servers.json"),
        }
        : null;
}
