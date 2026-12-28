using OpenIGI.Core.Configuration;
using OpenIGI.Game.Events;
using OpenIGI.Modding;

namespace MyMod;

/// <summary>Writes a log for every playthrough, including those abandoned without an outcome.</summary>
public sealed class MissionLog : IOpenIgiMod
{
    /// <summary>Optional output directory. By default logs go under the player's OpenIGI directory.</summary>
    public string? LogDirectory { get; init; }

    /// <inheritdoc/>
    public void Configure(IModBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        // Each session owns its own listeners. A menu preview can load tables without starting a mission.
        builder.OnStarted(session =>
        {
            StreamWriter? log = null;
            long playthrough = 0;
            session.Events.Subscribe((in MissionStarted started) =>
            {
                string directory = LogDirectory ?? Path.Combine(SettingsPaths.GetUserDirectory(), "logs");
                Directory.CreateDirectory(directory);
                string file = $"{session.Manifest.Id}-{started.Title.Id}-{started.MissionId}-{started.PlaythroughId}.log";
                playthrough = started.PlaythroughId;
                log = File.AppendText(Path.Combine(directory, file));
                log.WriteLine($"Started {started.Title.Id} mission {started.MissionId}, playthrough {playthrough}.");
            });

            session.Events.Subscribe((in HumanKilled killed) => log?.WriteLine($"Casualty {killed.TaskId}, team {killed.Team}."));
            session.Events.Subscribe((in MissionUnloading unloading) =>
            {
                if (unloading.PlaythroughId == playthrough && log is { } closing)
                {
                    log = null;
                    using (closing)
                    {
                        closing.WriteLine($"Unloaded playthrough {playthrough}.");
                    }
                }
            });
        });
    }
}
