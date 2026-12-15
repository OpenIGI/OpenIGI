using OpenIGI.Audio;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Host;
using OpenIGI.Platform.Headless;
using OpenIGI.Rendering.Headless;
using OpenIGI.Scripting.Runtime;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Mission 1's alarm heard through the host: where its speakers sound from, and how many voices each holds.</summary>
public sealed class AlarmSoundTests : IDisposable
{
    private readonly AiScenarioSupport _support = new();

    [RequiresGameDataFact]
    public void Mission_one_alarm_sounds_once_from_each_of_its_two_speakers()
    {
        RecordingAudioDevice audio = new() { VoiceCount = 256 };
        using RecordingGraphicsDevice device = new();
        GameHost host = _support.Host(device, new HeadlessGameWindow(), new Factory(audio), "-mission", "1", "-skipcutscene", "-lockstep", "-nosave", "-frames", "1000000");
        host.Start();
        for (int i = 0; i < 20_000 && (host.Player() is null || host.Soldiers() is null); i++)
        {
            Assert.True(host.Step());
        }

        for (int i = 0; i < 60; i++)
        {
            Assert.True(host.Step());
        }

        int before = audio.Played.Count;

        // The latch AlarmControl_98's alarm expression reads ("EditVariable_97.nValue == 1"), as a switch or camera sets it.
        Assert.True(host.Loop().Variables.TryWrite("EditVariable_97.nValue", QvmValue.FromInt32(1)));
        for (int i = 0; i < 30; i++)
        {
            Assert.True(host.Step());
        }

        // alarmsystem_working: the definition's 40 m / 80 m.
        RecordingAudioDevice.PlayedVoice[] sirens = audio.Played
            .Skip(before)
            .Where(static voice => voice.Parameters is { Looping: true, MinimumDistance: 40f, MaximumDistance: 80f })
            .ToArray();
        string described = string.Join("; ", sirens.Select(static s => $"{s.Parameters.IsPositional}@{s.Parameters.Position}"));

        Assert.True(sirens.Length == 2, $"{sirens.Length} siren voice(s): {described}");
        Assert.All(sirens, static voice => Assert.True(voice.Parameters.IsPositional));
        Assert.Equal(2, sirens.Select(static voice => voice.Parameters.Position).Distinct().Count());
        host.Stop();
    }

    /// <inheritdoc/>
    public void Dispose() => _support.Dispose();

    private sealed class Factory(RecordingAudioDevice device) : IAudioDeviceFactory
    {
        public IAudioDevice Open(AudioDeviceOptions options, IOpenIgiLogger logger) => device;
    }
}
