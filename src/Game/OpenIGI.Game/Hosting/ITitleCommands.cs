using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Game.Hosting;

/// <summary>A title's gameplay that brings console commands of its own, for scripted captures and tests to stage what they need.</summary>
public interface ITitleCommands
{
    /// <summary>Registers the title's commands.</summary>
    /// <param name="console">The console.</param>
    /// <param name="logger">Where the commands report, for a headless run with no scrollback.</param>
    void Register(ConsoleSystem console, IOpenIgiLogger logger);
}
