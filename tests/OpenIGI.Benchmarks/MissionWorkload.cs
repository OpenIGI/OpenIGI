using System.Diagnostics;
using System.Globalization;
using BenchmarkDotNet.Loggers;
using NullLogger = OpenIGI.Core.Diagnostics.NullLogger;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Game.Replays;
using OpenIGI.Simulation.Composition;

namespace OpenIGI.Benchmarks;

/// <summary>Measures real mission loads and fixed ticks, retaining the cold run and the slowest samples.</summary>
internal static class MissionWorkload
{
    public static int Run(string[] args)
    {
        if (args.Length is < 3 or > 5 || !SimulationCatalog.TryResolve(args[1], out SimulationPackage? package)
            || !Positive(args[2], out int mission) || !Positive(args.ElementAtOrDefault(3) ?? "5", out int cycles)
            || !Positive(args.ElementAtOrDefault(4) ?? "450", out int ticks))
        {
            ConsoleLogger.Default.WriteLine(LogKind.Error, "Usage: --mission <igi1|igi2> <id> [cycles] [ticks per cycle]");
            return 2;
        }

        long start = Stopwatch.GetTimestamp();
        string[] roots = SimulationInstallation.Installs(package.Title);
        using SimulationSession? game = SimulationInstallation.OpenPlayable(package, roots, NullLogger.Instance, mission);
        if (game is null)
        {
            ConsoleLogger.Default.WriteLine(LogKind.Error, $"Mission {mission} is missing. Set {package.Title.GamePathVariable}.");
            return 2;
        }

        double openMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Write($"# {package.Title.Id} mission {mission}, {ticks} ticks, open {openMs:F3} ms");
        ConsoleLogger.Default.WriteLine(LogKind.Result,
            "cycle,load_ms,load_bytes,tick_mean_us,tick_p50_us,tick_p95_us,tick_max_us,bytes_per_tick,release_ms,live_bytes,resident_bytes,digest");
        ulong? first = null;
        double[] durations = new double[ticks];
        using Process process = Process.GetCurrentProcess();
        for (int cycle = 1; cycle <= cycles; cycle++)
        {
            long allocated = GC.GetTotalAllocatedBytes(precise: true);
            start = Stopwatch.GetTimestamp();
            game.StartMission(mission);
            double loadMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            long loadBytes = GC.GetTotalAllocatedBytes(precise: true) - allocated;

            allocated = GC.GetTotalAllocatedBytes(precise: true);
            for (int i = 0; i < ticks; i++)
            {
                PlayerAction move = i < 90 ? PlayerAction.MoveUp : 0;
                TitlePlayerInput command = new(0, 0, move, i == 0 ? move : 0, 1f, false, BreakCutscene: true);
                start = Stopwatch.GetTimestamp();
                game.Step(command);
                durations[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            }

            long tickBytes = GC.GetTotalAllocatedBytes(precise: true) - allocated;
            ulong digest = PlaythroughDigest.Of(game.Ticks, game.Loop.Variables, game.Gameplay, game.Player);
            first ??= digest;
            if (game.Ticks != ticks || digest != first)
            {
                ConsoleLogger.Default.WriteLine(LogKind.Error, $"Cycle {cycle} reached tick {game.Ticks}, digest {digest:X16}. Expected {ticks}, {first:X16}.");
                return 1;
            }

            start = Stopwatch.GetTimestamp();
            game.ReleaseMission();
            double releaseMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            // Deliberately collect outside the timed interval, at the same unloaded boundary on every pass.
            long live = GC.GetTotalMemory(forceFullCollection: true);
            process.Refresh();
            Array.Sort(durations);
            double p95 = durations[(int)Math.Ceiling(0.95 * ticks) - 1];
            Write($"{cycle},{loadMs:F3},{loadBytes},{durations.Average():F3},{durations[(ticks - 1) / 2]:F3},{p95:F3},{durations[^1]:F3},{tickBytes / ticks},{releaseMs:F3},{live},{process.WorkingSet64},{digest:X16}");
        }

        return 0;
    }

    private static void Write(FormattableString line) =>
        ConsoleLogger.Default.WriteLine(LogKind.Result, line.ToString(CultureInfo.InvariantCulture));

    private static bool Positive(string value, out int number) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number > 0;
}
