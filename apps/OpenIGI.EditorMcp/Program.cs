using System.Globalization;
using OpenIGI.Audio;
using OpenIGI.Composition;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Threading;
using OpenIGI.Core.Titles;
using OpenIGI.Editor;
using OpenIGI.Engine.Configuration;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Host;
using OpenIGI.Host.Configuration;
using OpenIGI.Host.Infrastructure;
using OpenIGI.Mcp;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;

// openigi-editor-mcp [-title igi1|igi2] [-game <dir>] [-mission <id>]
//
// The editor inside a windowless game, its tools answered on standard input and output: a client starts this program and
// talks to it. Standard output carries the protocol alone; everything logged goes to standard error.
const string LogCategory = "EditorMcp";

#pragma warning disable RS0030 // This program's standard streams are the protocol (output) and its log (error).
TextWriter protocolOut = Console.Out;
TextReader protocolIn = Console.In;
using LogRouter logger = new(LogLevelPolicy.FromEnvironment(LogLevel.Information), replayCapacity: 0);
logger.AddSink(new ConsoleSink(Console.Error, Console.Error, ConsoleSinkLayout.Plain));
#pragma warning restore RS0030

string? Option(string name)
{
    int at = Array.FindIndex(args, a => a.Equals(name, StringComparison.OrdinalIgnoreCase));
    return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
}

if (!TitleCatalog.TryResolve(Option("-title") ?? "igi1", out IGameTitleRuntime? runtime))
{
    logger.Error(LogCategory, $"Unknown title; -title {TitleCatalog.KnownTitleIds}.");
    return 2;
}

GameTitle title = runtime.Title;
string? gamePath = Option("-game") ?? Environment.GetEnvironmentVariable(TitleCatalog.GamePathVariableFor(title)) ?? (GameInstalls.Find(title) is [var found, ..] ? found : null);
if (string.IsNullOrWhiteSpace(gamePath) || !Directory.Exists(gamePath))
{
    logger.Error(LogCategory, $"No {title.DisplayName} installation: pass -game <dir> or set {TitleCatalog.GamePathVariableFor(title)}.");
    return 2;
}

int mission = int.TryParse(Option("-mission"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int m) ? m : 1;
logger.Information(LogCategory, $"{title.DisplayName} from {gamePath}; the editor opens on mission {mission}.");

VirtualFileSystem fileSystem = new(logger);
fileSystem.RegisterDevice(new LocalFileDevice(gamePath));
FileSystemConfig.LoadOrDefault(Path.Combine(gamePath, FileSystemConfig.DefaultFileName), runtime.Layout).ApplyTo(fileSystem);

// No settings of the player's are written by a run of this program; the editor opens on the mission once the game is up.
HostOptions options = HostOptions.Parse(["-nosave", "-skipcutscene", "+editor", mission.ToString(CultureInfo.InvariantCulture)]);
using RecordingGraphicsDevice device = new() { IsRecording = false };
using GameHost host = new(
    new HeadlessPlatformHost(),
    new HeadlessGameWindow(),
    device,
    NullAudioDeviceFactory.Instance,
    InlineWorkScheduler.Instance,
    AlwaysReadyLoadGate.Instance,
    TitleCatalog.Catalog,
    title,
    fileSystem,
    options,
    gamePath,
    logger);

using CancellationTokenSource stopping = new();
Task? serving = null;
EditorFactory editors = new() { DrawsPictures = false };
editors.AutomationReady += server =>
{
    // One session's tools for the life of the program; the protocol runs beside the frames, its calls posted to them.
    if (serving is null)
    {
        McpStdioTransport transport = new(server, protocolIn, protocolOut, logger);
        serving = Task.Run(async () =>
        {
            using (transport)
            {
                await transport.RunAsync(stopping.Token).ConfigureAwait(false);
            }

            logger.Information(LogCategory, "The client has gone; stopping.");
            await stopping.CancelAsync().ConfigureAwait(false);
        });
    }
};
host.EditorFactory = editors;

host.Start();
while (!stopping.IsCancellationRequested && host.Step())
{
    Thread.Sleep(1);
}

host.Stop();
await stopping.CancelAsync().ConfigureAwait(false);
if (serving is not null)
{
    await serving.ConfigureAwait(false);
}

return 0;
