using System.Runtime.CompilerServices;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Host;
using OpenIGI.Host.Multiplayer;
using OpenIGI.Net;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

[Collection(AiScenarioSupport.CollectionName)]
public sealed class HostLifetimeTests
{
    [RequiresGameDataFact]
    public void Rebuilding_a_client_keeps_the_transfer_and_drops_the_old_file_readers()
    {
        LoopbackNetwork network = new();
        using LoopbackTransport remote = network.Open(26001);
        SessionClient client = new(network.Open(), remote.LocalAddress, new JoinRequest("player", "test", string.Empty), "igi1", NullLogger.Instance);
        using MultiplayerLifetime lifetime = new(client);
        using HeadlessGameWindow window = new();
        WeakReference previous = AttachAndClose(window, lifetime);
        SessionFileSync files = Assert.IsType<SessionFileSync>(client.Files);
        Func<string, bool> ready = Assert.IsType<Func<string, bool>>(client.MapFilesInPlace);
        Assert.False(ready("custom"));
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(previous.IsAlive);

        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost next = support.Host(device, window, "-mission", "1", "-lockstep");
        next.AttachMultiplayer(lifetime);
        Assert.Same(client, next.TickObserver);
        Assert.Same(files, client.Files);
        Assert.True(ready("custom"));
        Assert.False(client.IsDisposed);
    }

    [RequiresGameDataFact]
    public void A_listen_server_releases_its_file_source_and_map_vote_on_renderer_change()
    {
        LoopbackNetwork network = new();
        HostedSession server = new(network.Open(26001),
            new HostedSessionOptions("coop", 4, string.Empty, "coop", "1", "test", IncludesHost: true), "igi1", 30, NullLogger.Instance);
        using MultiplayerLifetime lifetime = new(server);
        using HeadlessGameWindow window = new();
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using (GameHost host = support.Host(device, window, "-mission", "1", "-lockstep", "-skipcutscene"))
        {
            host.AttachMultiplayer(lifetime);
            host.Start();
            for (int i = 0; i < 24; i++)
            {
                Assert.True(host.Step());
            }

            Assert.NotNull(server.Files);
            Assert.NotNull(server.ChangeMap);
        }

        Assert.False(server.IsDisposed);
        Assert.Null(server.Files);
        Assert.Null(server.ChangeMap);
        using GameHost next = support.Host(device, window, "-mission", "1", "-lockstep");
        next.AttachMultiplayer(lifetime);
        Assert.Same(server, next.TickObserver);
        Assert.NotNull(server.Files);
    }

    [RequiresGameDataFact]
    public void A_session_abandoned_before_a_renderer_change_stays_closed()
    {
        LoopbackNetwork network = new();
        HostedSession server = new(network.Open(26001),
            new HostedSessionOptions("coop", 4, string.Empty, "coop", "1", "test", IncludesHost: true), "igi1", 30, NullLogger.Instance);
        using MultiplayerLifetime lifetime = new(server);
        using HeadlessGameWindow window = new();
        AttachAndClose(window, lifetime);
        server.Dispose();
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost next = support.Host(device, window, "-mission", "1", "-lockstep");
        next.AttachMultiplayer(lifetime);
        Assert.False(next.InSession);
        Assert.Throws<ObjectDisposedException>(() => next.TickObserver = server);
        Assert.False(next.InSession);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AttachAndClose(HeadlessGameWindow window, MultiplayerLifetime lifetime)
    {
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = support.Host(device, window, "-mission", "1", "-lockstep");
        host.AttachMultiplayer(lifetime);
        Assert.True(host.InSession);
        return new WeakReference(host);
    }

    [RequiresGameDataTheory]
    [InlineData("-mission")]
    [InlineData("-entrycam")]
    public void A_closed_client_is_collectible_while_the_process_and_window_live_on(string start)
    {
        using HeadlessGameWindow window = new();
        WeakReference previous = PlayAndClose(window, start);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(previous.IsAlive);
        GC.KeepAlive(window);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference PlayAndClose(HeadlessGameWindow window, string start)
    {
        using AiScenarioSupport support = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        using GameHost host = support.Host(device, window, start, "1", "-lockstep", "-skipcutscene");
        host.Start();
        for (int frame = 0; frame < 24; frame++)
        {
            Assert.True(host.Step());
        }

        host.Stop();
        return new WeakReference(host);
    }

    [RequiresGameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_window_and_settings_outlive_the_frame_loop_without_retaining_its_device(bool explicitStop)
    {
        using AiScenarioSupport support = new();
        using HeadlessGameWindow window = new();
        using RecordingGraphicsDevice device = new() { IsRecording = false };
        bool saved = FrameCVars.VSync.StoredValue;
        GameHost host = support.Host(device, window, "-mission", "1", "-lockstep", "-skipcutscene");
        try
        {
            host.Start();
            window.Resize(880, 660);
            Assert.Equal(880, device.CurrentMode.Width);
            FrameCVars.VSync.Value = !FrameCVars.VSync.Value;
            Assert.Equal(FrameCVars.VSync.Value, device.VSyncEnabled);
            if (explicitStop)
            {
                host.Stop();
            }
            else
            {
                host.Dispose();
            }

            Assert.False(host.Step());
            window.Resize(800, 600);
            Assert.Equal(880, device.CurrentMode.Width);
            bool before = device.VSyncEnabled;
            FrameCVars.VSync.Value = !before;
            Assert.Equal(before, device.VSyncEnabled);
        }
        finally
        {
            if (explicitStop)
            {
                host.Dispose();
            }

            FrameCVars.VSync.Value = saved;
        }
    }
}
