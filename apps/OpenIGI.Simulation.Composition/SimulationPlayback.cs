using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Events;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Game.Scoring;

namespace OpenIGI.Simulation.Composition;

/// <summary>Plays one bounded input tape on an installation without creating a client.</summary>
/// <remarks>
/// Opening the installation exposes its catalogue and file layers to the verifier.
/// The tape's settings are applied only once the caller starts playback. Disposing
/// the session restores them even if loading or simulating the mission failed.
/// </remarks>
internal sealed class SimulationPlayback : IDisposable
{
    private readonly ReplayFile _replay;
    private readonly ReplaySettingLease _settings;
    private bool _started;

    internal SimulationPlayback(SimulationPackage package, string gamePath, ReplayFile replay, IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(replay);
        if (replay.Header.Title != package.Title.Id)
        {
            throw new ArgumentException("The recording belongs to another game.", nameof(replay));
        }

        _replay = replay;
        Game = SimulationInstallation.Open(package, gamePath, logger, new SimulationSettings
        {
            Difficulty = (AiDifficulty)Math.Clamp(replay.Header.Difficulty, 0, 2),
            PlayCutscenes = replay.Header.PlaysCutscenes,
        });
        _settings = new ReplaySettingLease(logger);
    }

    internal SimulationSession Game { get; }

    internal sealed record Result(
        bool Finished,
        int Matched,
        int? PartedAt,
        int? CompletedAt,
        MissionScore? Score,
        GhostTrack Ghost,
        int Rank,
        string EndKit);

    internal Result Run(Action<SimulationSession, string[]>? solver = null)
    {
        if (_started)
        {
            throw new InvalidOperationException("The recording has already started.");
        }

        _started = true;
        SimulationSession game = Game;
        ReplayFile replay = _replay;
        _settings.Apply(replay.Header);
        game.StartMission(replay.Header.Mission);
        InputTape tape = replay.Tape;
        GhostTrack ghost = new();
        CutsceneClock scenes = new();
        IGhostSource? source = game.Gameplay as IGhostSource ?? game.Player as IGhostSource;
        ReplayTimeline.Listen(game.Title.Services.Require<GameEvents>(), (kind, detail) => ghost.Event(game.Ticks, kind, detail));
        bool held = false;
        int matched = 0;
        int? partedAt = null;
        ReplayCompletion? completed = null;
        long playthrough = game.PlaythroughId;
        for (int tick = 0; tick < tape.Length; tick++)
        {
            if (solver is not null)
            {
                foreach (string command in tape.CommandsAt(tick))
                {
                    if (command.StartsWith("solver-", StringComparison.Ordinal))
                    {
                        solver(game, command.Split(' '));
                    }
                }
            }

            ReplayTimeline.BreakAt(tape, tick, game.World);
            game.Step(tape.InputAt(tick) ?? default);
            if (game.PlaythroughId != playthrough || game.Ticks != tick + 1)
            {
                return Snapshot(finished: false);
            }

            if (game.Outcome == TitleMissionOutcome.Completed && completed is null)
            {
                completed = ReplayCompletion.Capture(tick, replay.Header.Mission, game.Gameplay, game.Player);
                ghost.Event(tick, GhostEventKind.End, 1);
            }

            if (!ghost.IsFull && source?.GhostFrame() is { } frame)
            {
                ghost.Set(tick, frame);
            }
            if (tape.DigestAt(tick) is { } expected)
            {
                if (PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player) == expected)
                {
                    matched++;
                }
                else
                {
                    partedAt ??= tick;
                }
            }

            bool cut = game.World.Scenes?.IsPlaying == true || game.Player?.IsCutscenePlaying == true;
            bool next = scenes.Tick(cut, game.World.Scenes?.CanBreak == true);
            if (held != next)
            {
                ghost.Event(tick, GhostEventKind.Cutscene, next ? 1 : 0);
                held = next;
            }
        }

        return Snapshot(finished: true);

        Result Snapshot(bool finished) => new(finished, matched, partedAt, completed?.Tick, completed?.Score,
            ghost, completed?.Rank ?? -1, completed?.EndKit ?? string.Empty);
    }

    public void Dispose()
    {
        try
        {
            Game.Dispose();
        }
        finally
        {
            _settings.Dispose();
        }
    }
}
