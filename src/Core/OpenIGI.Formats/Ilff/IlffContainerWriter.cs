using System.Buffers.Binary;
using OpenIGI.Core;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Formats.Ilff;

/// <summary>
/// Builds an <c>ILFF</c> container of any form type: the shape behind <c>.res</c> archives and <c>.mef</c> models alike.
/// </summary>
/// <remarks>
/// <para>
/// The counterpart to <see cref="IlffContainer"/>. A payload sits at <c>alignUp(chunkOffset + 16, chunkAlign)</c>, measured
/// from the container's own base, and a chunk advances by <c>alignUp(payloadEnd, chunkAlign) - chunkOffset</c>, with zero on
/// the last one to end the walk. Those are the rules every retail archive rebuilds byte for byte under (see
/// <see cref="IresWriter"/>, which writes its archives through this).
/// </para>
/// <para>
/// An empty payload is a real chunk and is kept: a retail model carries empty <c>ATTA</c>, <c>TROP</c> and collision chunks,
/// and a reader that finds a chunk by its tag must still find it.
/// </para>
/// </remarks>
public static class IlffContainerWriter
{
    /// <summary>One chunk to write.</summary>
    /// <param name="Id">Its tag, as it appears in the file.</param>
    /// <param name="Align">What its payload is aligned to; a power of two no greater than the container's.</param>
    /// <param name="Payload">Its bytes.</param>
    public readonly record struct Chunk(FourCc Id, int Align, ReadOnlyMemory<byte> Payload);

    /// <summary>Encodes a container holding the given chunks, in order.</summary>
    /// <param name="formType">The container's form type, as <c>IRES</c> or <c>OCEM</c>.</param>
    /// <param name="chunks">The chunks.</param>
    /// <param name="alignment">The container's alignment; a power of two.</param>
    /// <returns>The complete container bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="chunks"/> is <see langword="null"/>.</exception>
    /// <exception cref="IlffFormatException">
    /// There is no chunk, an alignment is not a power of two or exceeds the container's, or the container would pass what its
    /// own size field can record.
    /// </exception>
    public static byte[] Write(FourCc formType, IReadOnlyList<Chunk> chunks, int alignment)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        if (!IgiMath.IsPowerOfTwo(alignment))
        {
            throw new IlffFormatException($"Container alignment {alignment} is not a power of two.");
        }

        if (chunks.Count == 0)
        {
            throw new IlffFormatException("A container needs at least one chunk; an empty one has no chunk to end the walk.");
        }

        // Laid out first, then written, because a chunk's advance depends on where its payload landed and the container's
        // size is only known once the last one has.
        int[] offsets = new int[chunks.Count];
        int[] payloads = new int[chunks.Count];
        long cursor = IgiMath.AlignUp(IlffContainer.HeaderSize, alignment);
        for (int i = 0; i < chunks.Count; i++)
        {
            Chunk chunk = chunks[i];
            if (!IgiMath.IsPowerOfTwo(chunk.Align) || chunk.Align > alignment)
            {
                throw new IlffFormatException(
                    $"Chunk '{chunk.Id}' aligns to {chunk.Align}, which is not a power of two no greater than the container's {alignment}.");
            }

            long at = IgiMath.AlignUp(checked((int)(cursor + IlffChunk.HeaderSize)), chunk.Align);
            offsets[i] = checked((int)cursor);
            payloads[i] = checked((int)at);
            cursor = IgiMath.AlignUp(checked((int)(at + chunk.Payload.Length)), chunk.Align);
            if (cursor > int.MaxValue)
            {
                throw new IlffFormatException($"The container passes the {int.MaxValue}-byte limit its own size field can record.");
            }
        }

        byte[] file = new byte[cursor];
        Span<byte> span = file;
        IlffTags.Ilff.WriteTo(span);
        BinaryPrimitives.WriteUInt32LittleEndian(span[4..], (uint)file.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(span[8..], (uint)alignment);
        BinaryPrimitives.WriteUInt32LittleEndian(span[12..], 0);
        formType.WriteTo(span[16..]);

        for (int i = 0; i < chunks.Count; i++)
        {
            Chunk chunk = chunks[i];
            int offset = offsets[i];
            chunk.Id.WriteTo(span[offset..]);
            BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 4)..], (uint)chunk.Payload.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 8)..], (uint)chunk.Align);

            // Zero on the last chunk is what ends the walk.
            int next = i == chunks.Count - 1 ? 0 : offsets[i + 1] - offset;
            BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 12)..], (uint)next);
            chunk.Payload.Span.CopyTo(span[payloads[i]..]);
        }

        return file;
    }
}
