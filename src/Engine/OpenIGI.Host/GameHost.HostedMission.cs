using OpenIGI.Core.Configuration;
using OpenIGI.Game.Hosting;

namespace OpenIGI.Host;

/// <content>Which mission the host holds: one per game, made the first time the game is played and kept for the host's life.</content>
public sealed partial class GameHost
{
    private readonly MissionLifecycle _lifecycle = new();
    private IRiggedMission? Rigged => _hosted as IRiggedMission;

    // A replacement package gets its own session even when its game ID matches an earlier registration.
    private readonly Dictionary<SimulationPackage, IHostedMission> _titleMissions = new(ReferenceEqualityComparer.Instance);

    // The console a mission registers its commands in, once the host has started.
    private ConsoleSystem? _missionConsole;
    private readonly Dictionary<IHostedMission, ConsoleCommand[]> _missionCommands = new(ReferenceEqualityComparer.Instance);

    private void BindMission(SimulationPackage package)
    {
        if (!_titleMissions.TryGetValue(package, out IHostedMission? mission))
        {
            mission = package.CreateMission(_missionHost);
            _titleMissions.Add(package, mission);
            Welcome(mission);
        }

        if (_missionConsole is { } console && !ReferenceEquals(_hosted, mission))
        {
            UseMissionCommands(console, mission);
        }

        _hosted = mission;
        _mission = mission.World;
    }

    // Both games can own the same command name. Keep each mission's handlers with it while it is inactive.
    private void UseMissionCommands(ConsoleSystem console, IHostedMission mission)
    {
        CommandRegistry commands = console.Commands;
        if (_missionCommands.TryGetValue(_hosted, out ConsoleCommand[]? outgoing))
        {
            foreach (ConsoleCommand command in outgoing)
            {
                commands.Remove(command.Name);
            }
        }

        if (_missionCommands.TryGetValue(mission, out ConsoleCommand[]? incoming))
        {
            foreach (ConsoleCommand command in incoming)
            {
                commands.Add(command);
            }
        }
        else
        {
            int first = commands.All.Count;
            if (mission is ITitleCommands titleCommands)
            {
                titleCommands.Register(console, _logger);
            }

            if (mission is IRiggedMission rigged)
            {
                rigged.RegisterCommands(console, () => _inspectorEye, _logger);
            }

            _missionCommands.Add(mission, commands.All.Skip(first).ToArray());
        }
    }

    // A mission made after the host started is given what the first was given at startup.
    private void Welcome(IHostedMission mission)
    {
        if (_audioOut?.Sounds is not null && mission is IRiggedMission rigged)
        {
            rigged.Audio.OnDeviceOpened();
        }
    }
}
