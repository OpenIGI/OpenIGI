using OpenIGI.Audio;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Host.Audio;
using OpenIGI.Presentation.Hud.Remastered;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Tests for <see cref="DetectionSounds"/>: the threat display's recordings are built in and read.</summary>
public sealed class DetectionSoundsTests
{
    /// <summary>Every moment has its recording, under the name the display plays it by, as stereo sixteen-bit PCM of a few seconds.</summary>
    [Fact]
    public void EveryMomentHasItsRecording()
    {
        List<(string Name, AudioFormat Format, byte[] Pcm)> sounds = [.. DetectionSounds.All(NullLogger.Instance)];

        Assert.Equal(HudDetectionSounds.Names, sounds.Select(static s => s.Name));
        foreach ((string name, AudioFormat format, byte[] pcm) in sounds)
        {
            Assert.Equal(2, format.Channels);
            Assert.Equal(16, format.BitsPerSample);
            double seconds = pcm.Length / (double)(format.SampleRate * format.Channels * 2);
            Assert.InRange(seconds, 1.5, 3.5);
            Assert.True(pcm.Any(static b => b != 0), name);
        }
    }
}
