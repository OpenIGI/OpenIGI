using System.Globalization;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Host.Dedicated;
using OpenIGI.Simulation.Composition;
using OpenIGI.Host.Configuration;

namespace OpenIGI.Server;

/// <summary>Options used by the dedicated process in addition to the session and server configuration.</summary>
internal sealed class ServerStartup
{
    public const string Usage =
        "  -game <folder>          game installation\n" +
        "  -title <id>             game to run\n" +
        "  -mission <id>           first level, overrides the rotation\n" +
        "  -difficulty <level>     easy, normal or hard\n" +
        "  -content <folder>       content layer (repeat for additional folders)\n" +
        "  -contentprofile <file>  selected content profile\n" +
        "  -modifiers <code>       mission modifiers\n" +
        "  +<command> [arguments]  startup setting";

    public SimulationArguments Options { get; } = new();

    public bool Lockstep { get; private set; }

    public int Limit { get; private set; }

    public static ServerStartup Parse(string[] args)
    {
        ServerStartup startup = new();
        for (int i = 0; i < args.Length;)
        {
            if (startup.Options.Take(args, ref i))
            {
                continue;
            }

            string argument = args[i++];
            switch (argument.TrimStart('-', '/').ToLowerInvariant())
            {
                case "lockstep":
                    startup.Lockstep = true;
                    break;
                case "frames":
                    if (i >= args.Length || !int.TryParse(args[i++], NumberStyles.Integer, CultureInfo.InvariantCulture, out int limit) || limit < 0)
                    {
                        throw new ArgumentException("-frames expects a non-negative count.", nameof(args));
                    }
                    startup.Limit = limit;
                    break;
                case "nosave":
                case "nocutscenes":
                case "player":
                    break;
                case "vanilla":
                    startup.Options.AddCommand("g_preset vanilla");
                    break;
                default:
                    throw new ArgumentException($"Unknown server option '{argument}'.", nameof(args));
            }
        }

        return startup;
    }

    public (SimulationSession Game, ServerConfig Config, RotationEntry First) OpenGame(
        ServerConfig settings, string? mode, IOpenIgiLogger logger)
    {
        SimulationPackage? package = SimulationCatalog.All[0];
        if (Options.Title is { } requested && !SimulationCatalog.TryResolve(requested, out package))
        {
            throw new ArgumentException($"Unknown game '{requested}'. Choose from {string.Join(", ", SimulationCatalog.All.Select(p => p.Title.Id))}.");
        }

        GameTitle title = package.Title;
        string[] roots = SimulationInstallation.Installs(title, Options.GamePath);
        if (roots.Length == 0)
        {
            throw new ArgumentException($"No {title.DisplayName} installation. Pass -game <dir> or set {title.GamePathVariable}.");
        }

        // A demo or an incomplete installation may not contain the operator's rotation.
        SimulationSettings options = new() { Difficulty = Options.Difficulty ?? AiDifficulty.Normal };
        string? reason = null;
        foreach (string root in roots)
        {
            SimulationSession? game = SimulationInstallation.OpenPlayable(package, [root], logger,
                Options.StartMission, options, Options, online: true);
            if (game is null)
            {
                continue;
            }

            try
            {
                var (config, first) = settings.SelectMaps(game, Options.StartMission, mode, logger);
                logger.Information("Server", $"Game data from {game.GamePath}.");
                return (game, config, first);
            }
            catch (ArgumentException ex)
            {
                game.Dispose();
                reason = ex.Message;
                logger.Warning("Server", $"Skipping '{root}'. {reason}");
            }
        }

        throw new ArgumentException(reason ?? (Options.StartMission > 0
            ? $"The selected installation has no playable mission {Options.StartMission}."
            : $"No playable {title.DisplayName} maps were found."));
    }

    public void Apply(IOpenIgiLogger logger)
    {
        Game.Generated.CVarRegistrations.RegisterAll();
        using ConsoleSystem console = new() { CheatsLocked = static () => true };
        string path = SettingsPaths.GetSettingsPath();
        BuiltInConsoleCommands.Register(console, new DirectoryConsoleFileSystem(Path.GetDirectoryName(path) ?? SettingsPaths.PortableDirectory));
        if (!Lockstep && !SettingsFile.Load(console, path))
        {
            ExperiencePresetRegistry.Default.Apply(ExperiencePreset.Enhanced);
        }
        foreach (string command in Options.StartupCommands)
        {
            if (!console.Execute(command))
            {
                logger.Warning("Server", $"Could not apply startup command '{command.Split(' ')[0]}'.");
            }
        }
        PlayerCheatCVars.CheatsEnabled.Value = false;
    }
}
