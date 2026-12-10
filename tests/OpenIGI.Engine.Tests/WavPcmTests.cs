using System.Buffers.Binary;
using OpenIGI.Engine.Audio;
using Xunit;

namespace OpenIGI.Engine.Tests;

/// <summary>The little WAV reader behind the remaster's own added sounds.</summary>
public sealed class WavPcmTests
{
    [Fact]
    public void ReadsAPlainPcmWave()
    {
        byte[] pcm = [1, 2, 3, 4, 5, 6];
        byte[] file = Build(sampleRate: 44100, channels: 1, bitsPerSample: 16, pcm);

        Assert.True(WavPcm.TryRead(file, out var format, out byte[] read));
        Assert.Equal(44100, format.SampleRate);
        Assert.Equal(1, format.Channels);
        Assert.Equal(16, format.BitsPerSample);
        Assert.Equal(pcm, read);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(44)]
    public void RefusesWhatIsNotAWave(int length)
    {
        Assert.False(WavPcm.TryRead(new byte[length], out _, out _));
    }

    [Fact]
    public void RefusesACompressedFormat()
    {
        // Format tag 85 is MP3-in-WAV; the reader takes integer PCM only.
        byte[] file = Build(44100, 2, 16, [1, 2, 3, 4], formatTag: 85);
        Assert.False(WavPcm.TryRead(file, out _, out _));
    }

    /// <summary>
    /// A sound editor's 24-bit and float files come out as the game's 16-bit, and five channels keep their first two; a plain
    /// 16-bit stereo file is kept byte for byte.
    /// </summary>
    [Fact]
    public void Reads_any_editors_pcm_as_sixteen_bit_mono_or_stereo_for_the_game()
    {
        // One frame of 24-bit stereo: half scale up, half scale down.
        byte[] deep = Build(48000, 2, 24, [0x00, 0x00, 0x40, 0x00, 0x00, 0xC0]);
        Assert.True(WavPcm.TryReadForGame(deep, out var deepFormat, out byte[] deepPcm, out string? deepProblem), deepProblem);
        Assert.Equal((48000, 2, 16), (deepFormat.SampleRate, deepFormat.Channels, deepFormat.BitsPerSample));
        Assert.Equal([16384, -16384], [BinaryPrimitives.ReadInt16LittleEndian(deepPcm), BinaryPrimitives.ReadInt16LittleEndian(deepPcm.AsSpan(2))]);

        // One frame of five float channels: the first two are kept.
        byte[] floats = new byte[20];
        float[] values = [1f, -0.5f, 0.25f, 0.25f, 0.25f];
        for (int i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(floats.AsSpan(i * 4), values[i]);
        }

        Assert.True(WavPcm.TryReadForGame(Build(44100, 5, 32, floats, formatTag: 3), out var floatFormat, out byte[] floatPcm, out _));
        Assert.Equal(2, floatFormat.Channels);
        Assert.Equal([32767, -16384], [BinaryPrimitives.ReadInt16LittleEndian(floatPcm), BinaryPrimitives.ReadInt16LittleEndian(floatPcm.AsSpan(2))]);

        byte[] plain = [1, 2, 3, 4];
        Assert.True(WavPcm.TryReadForGame(Build(22050, 2, 16, plain), out _, out byte[] kept, out _));
        Assert.Equal(plain, kept);

        Assert.False(WavPcm.TryReadForGame(Build(44100, 2, 16, [1, 2, 3, 4], formatTag: 85), out _, out _, out string? refused));
        Assert.NotNull(refused);
    }

    private static byte[] Build(int sampleRate, int channels, int bitsPerSample, byte[] pcm, int formatTag = 1)
    {
        byte[] file = new byte[44 + pcm.Length];
        "RIFF"u8.CopyTo(file);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(4), 36 + pcm.Length);
        "WAVE"u8.CopyTo(file.AsSpan(8));
        "fmt "u8.CopyTo(file.AsSpan(12));
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(20), (ushort)formatTag);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(22), (ushort)channels);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(24), sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(28), sampleRate * channels * bitsPerSample / 8);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(32), (ushort)(channels * bitsPerSample / 8));
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(34), (ushort)bitsPerSample);
        "data"u8.CopyTo(file.AsSpan(36));
        BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(40), pcm.Length);
        pcm.CopyTo(file.AsSpan(44));
        return file;
    }
}
