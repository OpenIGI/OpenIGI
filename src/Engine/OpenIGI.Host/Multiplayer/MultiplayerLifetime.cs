using System.Diagnostics;
using OpenIGI.Core.Titles;

namespace OpenIGI.Host.Multiplayer;

/// <summary>Owns the connection and any local server across renderer changes.</summary>
/// <remarks>
/// The desktop passes this to each successive <see cref="GameHost"/>. The server and transport
/// belong to the application. File readers, map callbacks and the server browser belong to a client.
/// </remarks>
public sealed class MultiplayerLifetime : IDisposable
{
    private IMultiplayerSession? _session;
    private bool _disposed;

    /// <summary>Starts with an optional command-line connection.</summary>
    /// <param name="session">The session to own until the player leaves or the application closes.</param>
    public MultiplayerLifetime(IMultiplayerSession? session = null) => _session = session;

    internal IMultiplayerSession? Session => _session is { IsDisposed: false } ? _session : null;

    internal (int Mission, int Difficulty, bool Reloaded)? StartWhenReady { get; set; }
    internal Process? Server { get; private set; }
    internal DedicatedServerLaunch? Launch { get; private set; }

    internal void Join(IMultiplayerSession? session)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Leave();
        _session = session;
    }

    internal void Leave()
    {
        StartWhenReady = null;
        IMultiplayerSession? session = _session;
        _session = null;
        session?.Dispose();
    }

    internal void StartServer(DedicatedServerLaunch launch, string executable, string folder)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        StopServer();
        Server = launch.Start(executable, folder);
        Launch = launch;
    }

    internal void StopServer()
    {
        if (Server is { } server)
        {
            DedicatedServerLaunch.Stop(server);
            server.Dispose();
            Server = null;
            Launch = null;
        }
    }

    /// <summary>Leaves the session and shuts down the server started from the menu.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            Leave();
        }
        finally
        {
            StopServer();
        }
    }
}
