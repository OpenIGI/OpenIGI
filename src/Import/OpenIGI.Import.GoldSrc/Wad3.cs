using System.Buffers.Binary;
using System.Text;

namespace OpenIGI.Import.GoldSrc;

/// <summary>A Half-Life texture archive (<c>WAD3</c>): the pictures a map names but does not carry.</summary>
/// <remarks>
/// A <c>WAD3</c> magic, an entry count and the offset of the directory; each directory entry is 32 bytes -- offset, stored
/// size, size, type, compression, two pad bytes, and a 16-character name. Pictures are type <c>0x43</c>, uncompressed miptex
/// records the same as a map's own (<see cref="MipTexture"/>). Names are looked up without regard to case, as the engine does.
/// </remarks>
internal sealed class Wad3
{
    private const byte MipTextureType = 0x43;
    private readonly Dictionary<string, ReadOnlyMemory<byte>> _pictures;

    private Wad3(Dictionary<string, ReadOnlyMemory<byte>> pictures) => _pictures = pictures;

    /// <summary>Gets how many pictures it holds.</summary>
    public int Count => _pictures.Count;

    /// <summary>Reads an archive.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The archive, or <see langword="null"/> when the file is not one.</returns>
    public static Wad3? Read(ReadOnlyMemory<byte> data)
    {
        ReadOnlySpan<byte> span = data.Span;
        if (span.Length < 12 || !span[..4].SequenceEqual("WAD3"u8))
        {
            return null;
        }

        int count = BinaryPrimitives.ReadInt32LittleEndian(span[4..]);
        int directory = BinaryPrimitives.ReadInt32LittleEndian(span[8..]);
        Dictionary<string, ReadOnlyMemory<byte>> pictures = new(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < count; i++)
        {
            int at = directory + (i * 32);
            if (at < 0 || at + 32 > span.Length)
            {
                break;
            }

            ReadOnlySpan<byte> entry = span.Slice(at, 32);
            int offset = BinaryPrimitives.ReadInt32LittleEndian(entry);
            int size = BinaryPrimitives.ReadInt32LittleEndian(entry[4..]);
            if (entry[12] != MipTextureType || entry[13] != 0 || offset < 0 || size < 0 || (long)offset + size > span.Length)
            {
                continue;
            }

            ReadOnlySpan<byte> field = entry.Slice(16, 16);
            int end = field.IndexOf((byte)0);
            string name = Encoding.Latin1.GetString(end < 0 ? field : field[..end]);
            pictures.TryAdd(name, data.Slice(offset, size));
        }

        return new Wad3(pictures);
    }

    /// <summary>Gets a picture's miptex record.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="record">Receives the record.</param>
    /// <returns><see langword="true"/> when the archive holds it.</returns>
    public bool TryGet(string name, out ReadOnlyMemory<byte> record) => _pictures.TryGetValue(name, out record);
}
