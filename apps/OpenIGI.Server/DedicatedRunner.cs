using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Time;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Host.Dedicated;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Net;
using OpenIGI.Net.Identity;
using OpenIGI.Net.Rooms;
using OpenIGI.Net.Udp;
using OpenIGI.Net.WebRtc;

namespace OpenIGI.Server;

/// <summary>Connects a prepared game to the dedicated process transports and operator console.</summary>
internal static class DedicatedRunner
{
    private const string LogCategory = "Server";

    public static int Run(ServerStartup startup, SimulationSession game, ServerConfig config, RotationEntry first,
        bool console, IOpenIgiLogger logger)
    {
        GameTitle title = game.Package.Title;
        (int mission, string mode) = first;
        string version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "dev";
        string map = mission.ToString(CultureInfo.InvariantCulture);

        // Desktops on the UDP port; browsers (and desktops behind anything) through the room, when this machine can make WebRTC.
        INetTransport transport = UdpTransport.Open(config.Port);
        RoomTransport? room = null;
        if (config.Room && DataChannelPeerFactory.IsAvailable())
        {
            RoomRequest request = new(
                title.Id,
                MultiplayerProtocol.IdFor(title.Id).ToString("x16", CultureInfo.InvariantCulture),
                config.Name,
                map,
                mode,
                version,
                config.MaxPlayers,
                config.Public,
                config.Password.Length > 0,
                Net: MultiplayerProtocol.Version);
            // A server outlives any one room: when the master restarts, or is out of reach for longer than a room waits, it opens
            // another, so browsers can still join it weeks on.
            room = RoomTransport.Host(config.Master, request, new DataChannelPeerFactory(logger), logger, reopens: true);
            transport = new MultiTransport(transport, room);
        }
        else if (config.Room)
        {
            logger.Warning(LogCategory, "No WebRTC library beside the server: browsers cannot join it, desktops can.");
        }

        // A recording of the session is kept only where the server's settings ask for one.
        NetCVars.HostRecord.Value = config.RecordDemos;
        using HostedSession server = new(
            transport,
            new HostedSessionOptions(config.Name, config.MaxPlayers, config.Password, mode, map, version, IncludesHost: false, MaxPerAddress: config.MaxPerAddress),
            title.Id,
            GameClock.DefaultTickRate,
            logger);
        using DedicatedSimulation host = new(game, server, logger);
        if (!host.GoToMission(mission))
        {
            logger.Error(LogCategory, $"Mission {mission} is no longer available.");
            return 2;
        }

        BanList bans = new(config.BansFile);
        if (bans.Load() is { } banProblem)
        {
            logger.Warning(LogCategory, banProblem);
        }

        // The server's own key, which its match results and its heartbeats are signed with: the master counts its matches, and
        // lists it as official, once this key is registered there.
        using EcdsaPlayerIdentity statsKey = EcdsaPlayerIdentity.LoadOrCreate(config.StatsKeyFile);
        logger.Information(LogCategory, $"Stats key {PlayerIdentities.IdOf(statsKey.PublicKey)}: {Convert.ToBase64String(statsKey.PublicKey)}");
        var serverKey = new PlayerRequestSigner(statsKey);
        MasterHeartbeat? heartbeat = config.Public ? new MasterHeartbeat(config.Master, logger, serverKey) : null;
        using DedicatedServer dedicated = new(
            server,
            config,
            bans,
            host.GoToMission,
            logger,
            heartbeat,
            // A closed room is never named: browsers sent to it would only be told there is no such room.
            () => MasterHeartbeat.BodyOf(server, config, title.Id, version, room is { Status: not RoomStatus.Closed } open ? open.Code : null),
            () => host.MissionList)
        {
            Arenas = host.HasArena,
            Reporter = config.Public ? new MatchReporter(server, config.Master, serverKey, logger) : null,
        };
        if (MatchModes.IsVersus(mode) && !host.HasArena(mission))
        {
            logger.Warning(LogCategory, $"Mission {map} has no multiplayer layout, so {mode} plays it from the level's own start; the laid-out maps are {string.Join(", ", host.ArenaMissionList.Select(m => m.Id))}.");
        }
        logger.Information(
            LogCategory,
            $"{title.DisplayName} server '{config.Name}' on UDP {config.Port}, mission {map} ({mode}), up to {config.MaxPlayers} players, {(config.Public ? "listed" : "unlisted")}.");
        logger.Information(LogCategory, "Type help for the console's commands.");

        RunLoop(startup, host, dedicated, server, room, console, logger);
        logger.Information(LogCategory, $"Server stopped. Completed {game.Loop.Clock.TickCount} ticks in {host.ScheduledSteps} scheduled steps.");
        return 0;
    }

    private static void RunLoop(ServerStartup startup, DedicatedSimulation host, DedicatedServer dedicated,
        HostedSession server, RoomTransport? room, bool console, IOpenIgiLogger logger)
    {
        // Ctrl+C in the terminal, or a service manager's stop, ends the run between steps.
        using CancellationTokenSource stop = new();
        void Stop(PosixSignalContext context)
        {
            context.Cancel = true;
            stop.Cancel();
        }

        using PosixSignalRegistration interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
        using PosixSignalRegistration terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);

        // The operator's commands, read off the loop's thread and run on it. A server with no terminal (a service) reads none.
        ConcurrentQueue<string> commands = new();
        OperatorInput.Start(commands, always: console);

        using TimerResolution timer = TimerResolution.Fine();
        Stopwatch clock = Stopwatch.StartNew();
        string? roomTold = null;
        int lockstepPass = 0;
        double now = 0;
        if (startup.Lockstep)
        {
            server.TimeSource = () => now;
        }

        while (!stop.IsCancellationRequested && !dedicated.QuitAsked && host.HasMission && (startup.Limit == 0 || host.ScheduledSteps < startup.Limit))
        {
            now = startup.Lockstep
                ? (GameClock.Deadline(lockstepPass++, GameClock.DefaultTickRate) + 2.0) / 1000
                : clock.Elapsed.TotalSeconds;
            int remaining = startup.Limit == 0 ? GameClock.MaxCatchUpTicks : (int)(startup.Limit - host.ScheduledSteps);
            host.Pump(now, remaining);
            while (commands.TryDequeue(out string? line))
            {
                foreach (string answer in dedicated.Console.Execute(line))
                {
                    logger.Information(LogCategory, answer);
                }
            }

            dedicated.Tick(now);
            if (room?.Code is { } code && code != roomTold)
            {
                roomTold = code;
                logger.Information(LogCategory, $"Room {code}: browsers join with it at {RoomTransport.InviteLink(code)}.");
            }

            if (!startup.Lockstep)
            {
                Thread.Sleep(1);
            }
        }
    }
}
