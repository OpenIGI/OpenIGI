using System.Net.Sockets;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Hosting;
using OpenIGI.Host.Dedicated;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Server;

const string LogCategory = "Server";

if (FingerprintMode.Asked(args))
{
    return FingerprintMode.Run(args);
}

if (VerifyMode.Asked(args))
{
    return VerifyMode.Run(args);
}

if (VerifyWorker.Asked(args))
{
    return await VerifyWorker.RunAsync(args);
}

using LogRouter logger = new();
logger.AddSink(new ConsoleSink(minimumLevel: LogLevel.Information));

try
{
    string configPath = ServerConfig.DefaultFileName;
    string[] rest = ServerArguments.TakeConfig(args, ref configPath);
    SessionArguments session = SessionArguments.Parse(rest, out string[] hostArgs);
    ServerStartup startup = ServerStartup.Parse(hostArgs);
    ServerConfig settings = ServerArguments.ReadSettings(configPath, session, args, logger);
    if (settings.LogFile.Length > 0)
    {
        logger.AddSink(FileSink.Open(settings.LogFile, keep: 8, minimumLevel: LogLevel.Information));
    }

    startup.Apply(logger);
    string? mode = ServerArguments.Given(args, "-mode") ? session.Mode : null;
    (SimulationSession game, ServerConfig config, RotationEntry first) = startup.OpenGame(settings, mode, logger);
    using (game)
    {
        return DedicatedRunner.Run(startup, game, config, first, ServerArguments.Given(args, "-console"), logger);
    }
}
catch (ArgumentException ex)
{
    logger.Error(LogCategory, $"{ex.Message}\n\n  -config <file>          the server's settings (default server.cfg)\n\n{SessionArguments.Usage}\n\n{ServerStartup.Usage}");
    return 2;
}
catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or EngineFatalException or SocketException)
{
    logger.Error(LogCategory, ex.Message);
    return 2;
}
