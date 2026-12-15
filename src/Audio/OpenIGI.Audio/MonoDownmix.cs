using System.Buffers.Binary;

namespace OpenIGI.Audio;

/// <summary>Folds two-channel PCM down to one, for a backend that can place only a mono sound in the world.</summary>
/// <remarks>
/// <para>
/// OpenAL plays a buffer of more than one channel straight to the speakers: no position, no pan and no fall-off with
/// distance (OpenAL Soft's <c>AL_SOURCE_SPATIALIZE_SOFT</c> defaults to placing mono sources only). Project I.G.I.'s
/// DirectSound mixer has no such rule -- it hand-computes a volume and a pan for every placed sound, stereo or not
/// (<c>0x496E60</c>) -- and the retail bank has stereo sounds that are placed: of the 331 common sounds exactly two,
/// <c>alarm_1</c> (every alarm's siren) and <c>helicopter_1</c> (every helicopter's rotor), were heard at full volume
/// everywhere in a level. A placed voice plays the mono fold of its sound instead.
/// </para>
/// <para>
/// The fold is the mean of the two channels, which keeps a sound whose channels agree -- as these do -- at its own
/// loudness and can never clip.
/// </para>
/// </remarks>
public static class MonoDownmix
{
    /// <summary>Gets the format a sound of <paramref name="format"/> has once folded to one channel.</summary>
    /// <param name="format">The sound's format.</param>
    /// <returns>The same rate and sample size, one channel.</returns>
    public static AudioFormat Of(AudioFormat format) => new(format.SampleRate, 1, format.BitsPerSample);

    /// <summary>Folds interleaved two-channel PCM, eight-bit unsigned or sixteen-bit signed little-endian, to one channel.</summary>
    /// <param name="format">The two-channel format of <paramref name="pcm"/>.</param>
    /// <param name="pcm">The samples.</param>
    /// <returns>The mono samples, in <see cref="Of"/>'s format.</returns>
    /// <exception cref="ArgumentException">The format is not two channels of eight or sixteen bits.</exception>
    public static byte[] Fold(AudioFormat format, ReadOnlySpan<byte> pcm)
    {
        if (format.Channels != 2 || format.BitsPerSample is not (8 or 16))
        {
            throw new ArgumentException($"Only two channels of 8 or 16 bits fold; this is {format.Channels} of {format.BitsPerSample}.", nameof(format));
        }

        if (format.BitsPerSample == 8)
        {
            byte[] folded8 = new byte[pcm.Length / 2];
            for (int frame = 0; frame < folded8.Length; frame++)
            {
                folded8[frame] = (byte)((pcm[frame * 2] + pcm[(frame * 2) + 1] + 1) >> 1);
            }

            return folded8;
        }

        int frames = pcm.Length / 4;
        byte[] folded = new byte[frames * 2];
        for (int frame = 0; frame < frames; frame++)
        {
            int left = BinaryPrimitives.ReadInt16LittleEndian(pcm[(frame * 4)..]);
            int right = BinaryPrimitives.ReadInt16LittleEndian(pcm[((frame * 4) + 2)..]);
            BinaryPrimitives.WriteInt16LittleEndian(folded.AsSpan(frame * 2), (short)((left + right) >> 1));
        }

        return folded;
    }

    /// <summary>Folds interleaved two-channel sixteen-bit samples to one channel.</summary>
    /// <param name="interleaved">The left and right samples, frame by frame.</param>
    /// <param name="destination">Where the mono samples go; at least half as long.</param>
    /// <returns>The number of mono samples written.</returns>
    public static int Fold(ReadOnlySpan<short> interleaved, Span<short> destination)
    {
        int frames = interleaved.Length / 2;
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, frames, nameof(destination));
        for (int frame = 0; frame < frames; frame++)
        {
            destination[frame] = (short)((interleaved[frame * 2] + interleaved[(frame * 2) + 1]) >> 1);
        }

        return frames;
    }
}
