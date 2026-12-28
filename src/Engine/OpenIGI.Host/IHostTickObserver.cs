using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Host;

/// <summary>The host's observers.</summary>
public sealed partial class GameHost
{
    private IHostTickObserver? _tickObserver;

    /// <summary>Gets or sets what runs either side of each tick of the title's player, or <see langword="null"/>.</summary>
    /// <remarks>
    /// One set is a multiplayer session, and while it is set every cheat is held off (<see cref="Game.Player.PlayerCheatLock"/>)
    /// and the free camera is not offered: the session switches cheats off as it begins, and nothing turns them on until it
    /// ends. Every hit is marked and sounded while it runs, whatever the settings (<see cref="OpenIGI.Rendering.HudCVars.InSession"/>).
    /// And no save game is made, read or listed while it runs (<see cref="Game.Saves.SaveGameLock"/>).
    /// </remarks>
    public IHostTickObserver? TickObserver
    {
        get => _tickObserver;
        set
        {
            if (ReferenceEquals(value, _tickObserver))
            {
                return;
            }

            if (value is IMultiplayerSession session)
            {
                ObjectDisposedException.ThrowIf(session.IsDisposed, session);
            }

            bool was = _tickObserver is not null;
            if (_tickObserver is { } previous)
            {
                DetachSession(previous);
            }

            _tickObserver = value;
            if (value is not null)
            {
                AttachSessionFiles(value);
            }

            if (value is not null && !was)
            {
                Game.Player.PlayerCheatLock.Hold();
                Game.Saves.SaveGameLock.Hold();
                Game.Player.PlayerCheatCVars.CheatsEnabled.Value = false;
                OpenIGI.Rendering.HudCVars.InSession = true;
                _logger.Information("Coop", "Cheats and the free camera are off for the session.");
            }
            else if (value is null && was)
            {
                Game.Player.PlayerCheatLock.Release();
                Game.Saves.SaveGameLock.Release();
                OpenIGI.Rendering.HudCVars.InSession = false;
            }
        }
    }
}
