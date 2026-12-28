using System.Text.Json;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Replays;
using OpenIGI.Host.Content;
using OpenIGI.Simulation.Composition;

namespace OpenIGI.Server;

/// <summary>
/// The checker's official game files (<c>-fingerprints</c>): every mission's content fingerprint in every installation of each
/// game this machine checks in, written to standard output as one line of JSON. The checker sends it to the master, which
/// takes a run only from files one of these editions holds, and tells a player whose files are none of them before a run of
/// theirs is sent.
/// </summary>
internal static class FingerprintMode
{
    /// <summary>Gets whether the arguments ask for the fingerprints.</summary>
    /// <param name="args">The command line.</param>
    /// <returns>Whether they do.</returns>
    public static bool Asked(string[] args) => Array.Exists(args, static a => a.Equals("-fingerprints", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Writes the fingerprints: <c>{ "version": ..., "titles": { "igi1": { "1": [ ... ], ... }, ... } }</c>; or, with
    /// <c>-files &lt;title&gt; &lt;mission&gt;</c>, the files one mission's is made of in each installation, a line each (path, length,
    /// hash), to find the file that makes a player's differ.
    /// </summary>
    /// <param name="args">The command line.</param>
    /// <returns>The exit code: nought, or two where no game is installed here at all.</returns>
    public static int Run(string[] args)
    {
        int files = Array.FindIndex(args, static a => a.Equals("-files", StringComparison.OrdinalIgnoreCase));
        if (files >= 0)
        {
            if (files + 2 >= args.Length
                || !int.TryParse(args[files + 2], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int missionId))
            {
                return VerifyMode.Unchecked;
            }

            return Files(args[files + 1], missionId);
        }

        using LogRouter logger = new();
#pragma warning disable RS0030 // Its JSON is its standard output; its log goes to standard error.
        logger.AddSink(new ConsoleSink(Console.Error, Console.Error, minimumLevel: LogLevel.Error));
        using Stream stdout = Console.OpenStandardOutput();
#pragma warning restore RS0030

        Dictionary<string, SortedDictionary<int, SortedSet<string>>> titles = [];
        foreach (SimulationPackage package in SimulationCatalog.All)
        {
            var title = package.Title;
            foreach (string gamePath in SimulationInstallation.Installs(title))
            {
                using SimulationSession? game = SimulationInstallation.OpenPlayable(package, [gamePath], logger);
                if (game is null)
                {
                    continue;
                }
                GameplayFileRules rules = SessionContent.Rules(package.GameplayFiles, game.Missions);
                foreach (var map in game.Missions.InProgressionOrder())
                {
                    if (!SessionContent.HasLevelScript(game.Resources, map))
                    {
                        continue;
                    }
                    int mission = map.Id;
                    SortedDictionary<int, SortedSet<string>> missions = titles.TryGetValue(title.Id, out var known) ? known : titles[title.Id] = [];
                    string fingerprint = ContentFingerprint.Of(SessionContent.Files(game.Resources.FileSystem, rules, mission));
                    (missions.TryGetValue(mission, out SortedSet<string>? set) ? set : missions[mission] = new(StringComparer.Ordinal)).Add(fingerprint);
                }

            }
        }

        using (Utf8JsonWriter json = new(stdout))
        {
            json.WriteStartObject();
            json.WriteString("version", SessionContent.BuildVersion);
            json.WriteStartObject("titles");
            foreach ((string id, SortedDictionary<int, SortedSet<string>> missions) in titles)
            {
                json.WriteStartObject(id);
                foreach ((int mission, SortedSet<string> fingerprints) in missions)
                {
                    json.WriteStartArray(mission.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    foreach (string fingerprint in fingerprints)
                    {
                        json.WriteStringValue(fingerprint);
                    }

                    json.WriteEndArray();
                }

                json.WriteEndObject();
            }

            json.WriteEndObject();
            json.WriteEndObject();
        }

        stdout.WriteByte((byte)'\n');
        return titles.Count > 0 ? 0 : VerifyMode.Unchecked;
    }

    // One mission's files in each installation of its game, a line each.
    private static int Files(string titleId, int mission)
    {
        using LogRouter logger = new();
        if (!SimulationCatalog.TryResolve(titleId, out SimulationPackage? package))
        {
            return VerifyMode.Unchecked;
        }

#pragma warning disable RS0030 // A listing for a person, on standard output.
        TextWriter output = Console.Out;
#pragma warning restore RS0030
        bool found = false;
        foreach (string gamePath in SimulationInstallation.Installs(package.Title))
        {
            using SimulationSession? game = SimulationInstallation.OpenPlayable(package, [gamePath], logger, mission);
            if (game is null || mission <= 0)
            {
                continue;
            }

            found = true;
            GameplayFileRules rules = SessionContent.Rules(package.GameplayFiles, game.Missions);
            output.WriteLine($"# {gamePath}");
            foreach (Game.Multiplayer.SessionFile file in SessionContent.Files(game.Resources.FileSystem, rules, mission).Files.OrderBy(static f => f.Path, StringComparer.Ordinal))
            {
                output.WriteLine($"{file.Path} {file.Size} {Convert.ToHexStringLower(file.Hash)}");
            }
        }

        return found ? 0 : VerifyMode.Unchecked;
    }
}
