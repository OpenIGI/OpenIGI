using System.Buffers.Binary;
using OpenIGI.Audio.OpenAL;
using OpenIGI.Core.Numerics;
using Xunit;

namespace OpenIGI.Audio.Tests;

/// <summary>
/// The fold that lets OpenAL place a stereo sound: the alarm's siren and the helicopter's rotor are the retail bank's only
/// two stereo sounds that are heard from a place, and OpenAL plays a stereo buffer flat and full wherever it is.
/// </summary>
public sealed class MonoDownmixTests
{
    [Fact]
    public void Sixteen_bit_frames_fold_to_the_mean_of_their_channels()
    {
        byte[] pcm = Pcm16(1000, 3000, -32768, -32768, 32767, 32767, -5, 4);

        byte[] mono = MonoDownmix.Fold(new AudioFormat(22050, 2), pcm);

        Assert.Equal([2000, -32768, 32767, -1], Samples16(mono));
    }

    [Fact]
    public void Eight_bit_frames_fold_about_their_unsigned_middle()
    {
        byte[] mono = MonoDownmix.Fold(new AudioFormat(11025, 2, 8), [0, 255, 128, 128, 200, 100]);

        Assert.Equal([128, 128, 150], mono);
    }

    [Fact]
    public void The_folded_format_keeps_rate_and_sample_size()
    {
        Assert.Equal(new AudioFormat(22050, 1, 16), MonoDownmix.Of(new AudioFormat(22050, 2, 16)));
        Assert.Equal(new AudioFormat(11025, 1, 8), MonoDownmix.Of(new AudioFormat(11025, 2, 8)));
    }

    [Fact]
    public void Interleaved_stream_samples_fold_into_half_as_many()
    {
        short[] folded = new short[3];

        int count = MonoDownmix.Fold([10, 20, -10, -30, 7, 8], folded);

        Assert.Equal(3, count);
        Assert.Equal([15, -20, 7], folded);
    }

    [Fact]
    public void Only_two_channels_fold()
    {
        Assert.Throws<ArgumentException>(() => MonoDownmix.Fold(new AudioFormat(22050, 1), new byte[4]));
    }

    [Fact]
    public void A_placed_stereo_sound_plays_and_its_buffers_go_when_hardware_is_present()
    {
        using OpenAlAudioDevice device = new(AudioDeviceOptions.Default with { VoiceCount = 8 });
        if (!device.IsAvailable)
        {
            return;
        }

        AudioFormat stereo = new(22050, 2);
        AudioBufferHandle buffer = device.CreateBuffer(stereo, new byte[22050 / 20 * 4]);

        AudioVoiceHandle placed = device.Play(buffer, VoiceParameters.Default.At(new Vector3d(40, 0, 0), 1f, 80f));
        AudioVoiceHandle flat = device.Play(buffer, VoiceParameters.Default);

        Assert.True(device.IsPlaying(placed));
        Assert.True(device.IsPlaying(flat));
        device.DestroyBuffer(buffer);
        Assert.False(device.IsPlaying(placed));
        Assert.False(device.IsPlaying(flat));
    }

    private static byte[] Pcm16(params short[] samples)
    {
        byte[] pcm = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), samples[i]);
        }

        return pcm;
    }

    private static short[] Samples16(byte[] pcm)
    {
        short[] samples = new short[pcm.Length / 2];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(i * 2));
        }

        return samples;
    }
}
