using OpenIGI.Audio;
using OpenIGI.Composition;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Threading;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Configuration;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Hosting;
using OpenIGI.Host;
using OpenIGI.Host.Configuration;
using OpenIGI.Host.Infrastructure;
using OpenIGI.Host.Titles;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Parity.Tests;

/// <summary>
/// Each game is played on its own mission: a game that runs its level behind its player takes none of another game's
/// mission systems, and a switch of game takes up the other's mission and gives the first back unchanged.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class TitleSwitchTests
{
    private const int Leg = 60;

    [RequiresTitleDataFact("igi1", "igi2")]
    public void A_title_with_no_data_root_is_rejected_without_releasing_the_active_session()
    {
        Core.Configuration.CVarRegistry.Default.ResetAll();
        foreach (string? blankRoot in new string?[] { null, string.Empty, "   " })
        {
            using RecordingGraphicsDevice device = new();
            MemorySink logger = new();
            ITitleCatalog catalog = new BlankRootCatalog(TitleCatalog.Catalog, GameTitle.Igi2, blankRoot);
            using GameHost host = Open(GameDataSource.Igi1, device, catalog, logger);

            IHostedMission currentSession = host.HostedForTesting;
            host.RequestTitleSwitchForTesting(GameTitle.Igi2);

            Assert.False(host.SwitchTitleIfDueForTesting());
            Assert.Same(currentSession, host.HostedForTesting);
            Assert.Contains(
                logger.Snapshot(),
                record => record.Level == LogLevel.Warning
                    && record.Message.Contains(GameTitle.Igi2.DisplayName, StringComparison.Ordinal));
        }
    }

    [RequiresTitleDataFact("igi1", "igi2")]
    public void A_switch_of_game_takes_up_that_games_own_mission_and_back()
    {
        Core.Configuration.CVarRegistry.Default.ResetAll();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = Open(GameDataSource.Igi1, device, TitleCatalog.Catalog, NullLogger.Instance,
            "-titlecycle", Leg.ToString(System.Globalization.CultureInfo.InvariantCulture));
        host.Start();
        try
        {
            IHostedMission first = host.HostedForTesting;
            Assert.Equal(GameTitle.Igi1, host.ActiveTitle);

            // One leg on, the other game is up, on a mission of its own.
            Run(host, Leg + (Leg / 2));
            IHostedMission second = host.HostedForTesting;
            Assert.NotSame(first, second);
            Assert.Equal(GameTitle.Igi2, host.ActiveTitle);
            Assert.NotSame(first.World, second.World);

            // And back: the first game's mission is the one it had.
            Run(host, Leg);
            Assert.Same(first, host.HostedForTesting);
            Assert.Equal(GameTitle.Igi1, host.ActiveTitle);
        }
        finally
        {
            host.Stop();
        }
    }

    [RequiresTitleDataFact("igi2")]
    public void A_single_sequel_installation_runs_its_campaign_without_the_first_game()
    {
        Core.Configuration.CVarRegistry.Default.ResetAll();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        var data = GameDataSource.Igi2;
        ITitleCatalog only = TitleCatalog.Rooted(TitleCatalog.For(data.Title), data.RequireRoot());
        using GameHost host = Open(data, device, only, NullLogger.Instance, "-mission", "11", "-skipcutscene");
        host.Start();
        Run(host, Leg);
        Assert.Equal(GameTitle.Igi2, host.ActiveTitle);
        Assert.NotNull(host.TitlePlayerForTesting);
        Assert.Contains(host.MissionList, m => m.Id == 11);
        Assert.False(host.RequestTitle(GameTitle.Igi1.Id));
        Run(host, Leg);
        Assert.Equal(GameTitle.Igi2, host.ActiveTitle);
        host.Stop();
    }

    [RequiresTitleDataFact("igi1", "igi2")]
    public void A_menu_switch_and_return_leave_the_next_hosts_first_draws_unchanged()
    {
        string[] initial = FirstDraws();
        using (RecordingGraphicsDevice device = new() { IsRecording = false })
        using (GameHost menu = Open(GameDataSource.Igi2, device, TitleCatalog.Catalog, NullLogger.Instance))
        {
            menu.Start();
            Run(menu, Leg);
            Assert.True(menu.RequestTitle(GameTitle.Igi1.Id));
            Run(menu, Leg);
            Assert.Equal(GameTitle.Igi1, menu.ActiveTitle);
            Assert.True(menu.RequestTitle(GameTitle.Igi2.Id));
            Run(menu, Leg);
            Assert.Equal(GameTitle.Igi2, menu.ActiveTitle);
            menu.Stop();
        }

        Assert.Equal(initial, FirstDraws());
    }

    private static string[] FirstDraws()
    {
        using RecordingGraphicsDevice device = new();
        using GameHost host = ParityHost.Create(GameDataSource.Igi1, GameTitle.Igi1, 1, device, frames: 120);
        host.Start();
        string[] result = new string[12];
        for (int i = 0; i < result.Length; i++)
        {
            Assert.True(host.Step());
            result[i] = SimulationTraceTests.FrameHash(device);
        }

        host.Stop();
        Assert.Contains(result, draw => !draw.EndsWith(" 0", StringComparison.Ordinal));
        return result;
    }

    private static GameHost Open(
        GameDataSource data, RecordingGraphicsDevice device, ITitleCatalog catalog, IOpenIgiLogger logger, params string[] arguments)
    {
        string root = data.RequireRoot();
        IGameTitleRuntime runtime = TitleCatalog.For(data.Title);
        VirtualFileSystem files = new(logger);
        files.RegisterDevice(new LocalFileDevice(root));
        FileSystemConfig.LoadOrDefault(Path.Combine(root, FileSystemConfig.DefaultFileName), runtime.Layout).ApplyTo(files);
        return new GameHost(new HeadlessPlatformHost(), new HeadlessGameWindow(), device, NullAudioDeviceFactory.Instance,
            InlineWorkScheduler.Instance, AlwaysReadyLoadGate.Instance, catalog, data.Title, files,
            HostOptions.Parse(["-lockstep", "-nosave", .. arguments]), root, logger);
    }

    private static void Run(GameHost host, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            Assert.True(host.Step(), "the host stopped");
        }
    }

    private sealed class BlankRootCatalog(ITitleCatalog inner, GameTitle blankTitle, string? blankRoot) : ITitleCatalog
    {
        public IReadOnlyList<GameTitle> Titles => inner.Titles;

        public bool TryResolve(
            GameTitle title,
            [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TitleBinding? binding)
        {
            if (!inner.TryResolve(title, out binding))
            {
                return false;
            }

            if (title == blankTitle)
            {
                binding = binding with { DataRoot = blankRoot! };
            }

            return true;
        }
    }
}
