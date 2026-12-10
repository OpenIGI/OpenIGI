using System.Buffers.Binary;
using OpenIGI.Audio;

namespace OpenIGI.Engine.Audio;

/// <summary>
/// Reads a plain RIFF/WAVE file down to its PCM and format — the little the remaster's own sound
/// assets need.
/// </summary>
/// <remarks>
/// <para>
/// The retail data never ships a <c>.wav</c> — its sounds are ILSF, which <c>IlsfFile</c> reads.
/// This exists for the remaster track's <em>added</em> sounds, which are authored as ordinary PCM
/// WAV files under the application's own assets. Only uncompressed integer PCM is accepted; an
/// added asset can meet that bar by construction, so anything else is a preparation mistake worth
/// refusing loudly rather than decoding generously.
/// </para>
/// </remarks>
public static class WavPcm
{
    /// <summary>Tries to read a WAV file's format and PCM payload.</summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="format">Receives the sample format.</param>
    /// <param name="pcm">Receives the raw PCM, as the device uploads it.</param>
    /// <returns><see langword="false"/> when the bytes are not an uncompressed PCM WAV.</returns>
    public static bool TryRead(ReadOnlySpan<byte> bytes, out AudioFormat format, out byte[] pcm)
    {
        format = default;
        pcm = [];
        if (!TryParse(bytes, out Layout layout) || layout.Encoding != IntegerPcm || layout.BitsPerSample is not (8 or 16))
        {
            return false;
        }

        format = new AudioFormat(layout.SampleRate, layout.Channels, layout.BitsPerSample);
        pcm = bytes.Slice(layout.DataOffset, layout.DataLength).ToArray();
        return pcm.Length > 0;
    }

    /// <summary>
    /// Tries to read any uncompressed WAV a sound editor writes (8-, 16-, 24- or 32-bit integers, 32- or 64-bit floats, any
    /// number of channels) as what the game plays: 8- or 16-bit, one or two channels. Eight- and sixteen-bit mono and stereo
    /// are kept as they are; anything else becomes 16-bit, and more than two channels keep their first two (front left and
    /// right).
    /// </summary>
    /// <param name="bytes">The file's bytes.</param>
    /// <param name="format">Receives the sample format.</param>
    /// <param name="pcm">Receives the PCM.</param>
    /// <param name="problem">Why it could not be read, when it could not.</param>
    /// <returns>Whether it was read.</returns>
    public static bool TryReadForGame(ReadOnlySpan<byte> bytes, out AudioFormat format, out byte[] pcm, out string? problem)
    {
        format = default;
        pcm = [];
        if (!TryParse(bytes, out Layout layout))
        {
            problem = "it is not a RIFF/WAVE file with a format and a data chunk";
            return false;
        }

        bool integer = layout.Encoding == IntegerPcm && layout.BitsPerSample is 8 or 16 or 24 or 32;
        bool floating = layout.Encoding == FloatPcm && layout.BitsPerSample is 32 or 64;
        if (!integer && !floating)
        {
            problem = $"its samples are not uncompressed PCM the game can take (encoding {layout.Encoding}, {layout.BitsPerSample}-bit); save it as plain PCM";
            return false;
        }

        ReadOnlySpan<byte> data = bytes.Slice(layout.DataOffset, layout.DataLength);
        int sampleBytes = layout.BitsPerSample / 8;
        int frameBytes = sampleBytes * layout.Channels;
        int frames = data.Length / frameBytes;
        if (frames == 0)
        {
            problem = "it holds no samples";
            return false;
        }

        problem = null;
        if (integer && layout.BitsPerSample is 8 or 16 && layout.Channels <= 2)
        {
            format = new AudioFormat(layout.SampleRate, layout.Channels, layout.BitsPerSample);
            pcm = data[..(frames * frameBytes)].ToArray();
            return true;
        }

        int channels = Math.Min(layout.Channels, 2);
        pcm = new byte[frames * channels * 2];
        for (int frame = 0; frame < frames; frame++)
        {
            for (int channel = 0; channel < channels; channel++)
            {
                ReadOnlySpan<byte> sample = data.Slice((frame * frameBytes) + (channel * sampleBytes), sampleBytes);
                double value = floating
                    ? (sampleBytes == 4 ? BinaryPrimitives.ReadSingleLittleEndian(sample) : BinaryPrimitives.ReadDoubleLittleEndian(sample))
                    : sampleBytes switch
                    {
                        1 => (sample[0] - 128) / 128.0,
                        2 => BinaryPrimitives.ReadInt16LittleEndian(sample) / 32768.0,
                        3 => ((sample[2] << 24 | sample[1] << 16 | sample[0] << 8) >> 8) / 8388608.0,
                        _ => BinaryPrimitives.ReadInt32LittleEndian(sample) / 2147483648.0,
                    };
                short scaled = (short)Math.Clamp(Math.Round(value * 32767.0), short.MinValue, short.MaxValue);
                BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(((frame * channels) + channel) * 2), scaled);
            }
        }

        format = new AudioFormat(layout.SampleRate, channels, 16);
        return true;
    }

    private const int IntegerPcm = 1;
    private const int FloatPcm = 3;

    private readonly record struct Layout(int Encoding, int Channels, int SampleRate, int BitsPerSample, int DataOffset, int DataLength);

    // The format and where the samples are: 'RIFF' <size> 'WAVE', then chunks, little-endian like everything here.
    private static bool TryParse(ReadOnlySpan<byte> bytes, out Layout layout)
    {
        layout = default;
        if (bytes.Length < 44
            || !bytes[..4].SequenceEqual("RIFF"u8)
            || !bytes[8..12].SequenceEqual("WAVE"u8))
        {
            return false;
        }

        int encoding = 0;
        int sampleRate = 0;
        int channels = 0;
        int bitsPerSample = 0;
        bool formatRead = false;

        int offset = 12;
        while (offset + 8 <= bytes.Length)
        {
            ReadOnlySpan<byte> tag = bytes.Slice(offset, 4);
            int size = BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(offset + 4, 4));
            offset += 8;

            if (size < 0 || offset + size > bytes.Length)
            {
                return false;
            }

            if (tag.SequenceEqual("fmt "u8) && size >= 16)
            {
                // 0xFFFE is the extensible header, whose subformat's first word says what the samples are: the same 1 (integer
                // PCM) or 3 (floats) the plain header gives.
                encoding = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(offset, 2));
                channels = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(offset + 2, 2));
                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(bytes.Slice(offset + 4, 4));
                bitsPerSample = BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(offset + 14, 2));
                if (encoding == 0xFFFE)
                {
                    encoding = size >= 26 ? BinaryPrimitives.ReadUInt16LittleEndian(bytes.Slice(offset + 24, 2)) : IntegerPcm;
                }

                formatRead = true;
            }
            else if (tag.SequenceEqual("data"u8))
            {
                if (!formatRead || channels <= 0 || sampleRate <= 0 || bitsPerSample <= 0)
                {
                    return false;
                }

                layout = new Layout(encoding, channels, sampleRate, bitsPerSample, offset, size);
                return size > 0;
            }

            // Chunks are word-aligned; an odd size carries one pad byte.
            offset += size + (size & 1);
        }

        return false;
    }
}
