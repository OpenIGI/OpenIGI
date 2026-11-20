using System.Buffers.Binary;
using OpenIGI.Core.Graphics;
using OpenIGI.Formats.Textures;

namespace OpenIGI.Import.Source;

/// <summary>A Source engine texture (<c>.vtf</c>, versions 7.0 to 7.5): its largest picture, decoded.</summary>
/// <remarks>
/// <para>
/// A header (<c>VTF</c>, version, header size, width, height, flags, frames, first frame, reflectivity, bump scale, the
/// high-resolution format, the mip count, a thumbnail's format and size), then -- from 7.3 -- a table of resources, one of
/// them the high-resolution data's offset. The data holds the mips smallest first, each holding every frame (and face, and
/// slice); the largest mip's first frame is read.
/// </para>
/// <para>
/// Formats read: RGBA8888, ABGR8888, RGB888, BGR888, RGB565, I8, IA88, ARGB8888, BGRA8888, DXT1, DXT3, DXT5, BGRX8888,
/// BGR565, BGRA4444, DXT1 with one-bit alpha, BGRA5551, UV88 (as a picture). Others are refused.
/// </para>
/// </remarks>
internal static class Vtf
{
    private const uint HighResTag = 0x30;

    /// <summary>Decodes a texture's largest picture.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The picture, or <see langword="null"/> when it is not a texture this reads.</returns>
    public static TextureImage? Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length < 64 || !data[..4].SequenceEqual("VTF\0"u8))
        {
            return null;
        }

        int minor = BinaryPrimitives.ReadInt32LittleEndian(data[8..]);
        int headerSize = BinaryPrimitives.ReadInt32LittleEndian(data[12..]);
        int width = BinaryPrimitives.ReadUInt16LittleEndian(data[16..]);
        int height = BinaryPrimitives.ReadUInt16LittleEndian(data[18..]);
        int frames = Math.Max(1, (int)BinaryPrimitives.ReadUInt16LittleEndian(data[24..]));
        int format = BinaryPrimitives.ReadInt32LittleEndian(data[52..]);
        int mips = data[56];
        int thumbFormat = BinaryPrimitives.ReadInt32LittleEndian(data[57..]);
        int thumbWidth = data[61], thumbHeight = data[62];
        int depth = minor >= 2 && data.Length > 64 ? Math.Max(1, (int)BinaryPrimitives.ReadUInt16LittleEndian(data[63..])) : 1;
        int faces = (BinaryPrimitives.ReadUInt32LittleEndian(data[20..]) & 0x4000) != 0 ? (minor < 5 ? 7 : 6) : 1;
        if (width <= 0 || height <= 0 || width > 8192 || height > 8192 || mips <= 0)
        {
            return null;
        }

        // Where the high-resolution data starts: the resource table's entry from 7.3, else after the thumbnail.
        long start = headerSize + (thumbFormat == -1 ? 0 : Size(thumbFormat, thumbWidth, thumbHeight));
        if (minor >= 3 && data.Length >= 80)
        {
            int resources = BinaryPrimitives.ReadInt32LittleEndian(data[68..]);
            for (int i = 0; i < resources && 80 + ((i + 1) * 8) <= data.Length; i++)
            {
                ReadOnlySpan<byte> entry = data.Slice(80 + (i * 8), 8);
                if ((BinaryPrimitives.ReadUInt32LittleEndian(entry) & 0x00FFFFFF) == HighResTag)
                {
                    start = BinaryPrimitives.ReadUInt32LittleEndian(entry[4..]);
                }
            }
        }

        // The mips run smallest first; the largest is last.
        for (int mip = mips - 1; mip > 0; mip--)
        {
            int w = Math.Max(1, width >> mip), h = Math.Max(1, height >> mip), d = Math.Max(1, depth >> mip);
            long size = Size(format, w, h);
            if (size < 0)
            {
                return null;
            }

            start += size * frames * faces * d;
        }

        long level = Size(format, width, height);
        if (level <= 0 || start < 0 || start + level > data.Length)
        {
            return null;
        }

        Bgra32[] pixels = new Bgra32[width * height];
        if (!Pixels(data.Slice((int)start, (int)level), format, width, height, pixels))
        {
            return null;
        }

        return TextureImage.FromPixels(width, height, pixels);
    }

    // Bytes one level of a format takes; -1 for a format this does not read.
    private static long Size(int format, int w, int h) => format switch
    {
        13 or 20 => (long)Math.Max(1, (w + 3) / 4) * Math.Max(1, (h + 3) / 4) * 8,
        14 or 15 => (long)Math.Max(1, (w + 3) / 4) * Math.Max(1, (h + 3) / 4) * 16,
        0 or 1 or 11 or 12 or 16 => (long)w * h * 4,
        2 or 3 => (long)w * h * 3,
        4 or 6 or 17 or 19 or 21 or 22 => (long)w * h * 2,
        5 or 8 => (long)w * h,
        _ => -1,
    };

    private static bool Pixels(ReadOnlySpan<byte> src, int format, int w, int h, Span<Bgra32> dst)
    {
        switch (format)
        {
            case 13 or 20:
                BlockCodec.Decode(Padded(src, w, h, 8), (w + 3) & ~3, (h + 3) & ~3, BlockFormat.Bc1, Cropped(dst, w, h, out Bgra32[] bc1));
                Uncrop(bc1, w, h, dst);
                return true;
            case 14 or 15:
                BlockCodec.Decode(Padded(src, w, h, 16), (w + 3) & ~3, (h + 3) & ~3, format == 14 ? BlockFormat.Bc2 : BlockFormat.Bc3, Cropped(dst, w, h, out Bgra32[] bc));
                Uncrop(bc, w, h, dst);
                return true;
        }

        for (int i = 0; i < w * h; i++)
        {
            dst[i] = format switch
            {
                0 => new Bgra32(src[(i * 4) + 2], src[(i * 4) + 1], src[i * 4], src[(i * 4) + 3]),
                1 => new Bgra32(src[(i * 4) + 1], src[(i * 4) + 2], src[(i * 4) + 3], src[i * 4]),
                2 => new Bgra32(src[(i * 3) + 2], src[(i * 3) + 1], src[i * 3], 255),
                3 => new Bgra32(src[i * 3], src[(i * 3) + 1], src[(i * 3) + 2], 255),
                4 => From565(BinaryPrimitives.ReadUInt16LittleEndian(src[(i * 2)..]), swap: true),
                5 => new Bgra32(src[i], src[i], src[i], 255),
                6 => new Bgra32(src[i * 2], src[i * 2], src[i * 2], src[(i * 2) + 1]),
                8 => new Bgra32(0, 0, 0, src[i]),
                11 => new Bgra32(src[(i * 4) + 3], src[(i * 4) + 2], src[(i * 4) + 1], src[i * 4]),
                12 => new Bgra32(src[i * 4], src[(i * 4) + 1], src[(i * 4) + 2], src[(i * 4) + 3]),
                16 => new Bgra32(src[i * 4], src[(i * 4) + 1], src[(i * 4) + 2], 255),
                17 => From565(BinaryPrimitives.ReadUInt16LittleEndian(src[(i * 2)..]), swap: false),
                19 => From4444(BinaryPrimitives.ReadUInt16LittleEndian(src[(i * 2)..])),
                21 => From5551(BinaryPrimitives.ReadUInt16LittleEndian(src[(i * 2)..])),
                22 => new Bgra32(0, src[(i * 2) + 1], src[i * 2], 255),
                _ => default,
            };
        }

        return true;
    }

    // A level smaller than a block is still a whole block of data; decoded at the block-rounded size, then cropped.
    private static ReadOnlySpan<byte> Padded(ReadOnlySpan<byte> src, int w, int h, int blockBytes) =>
        src[..(Math.Max(1, (w + 3) / 4) * Math.Max(1, (h + 3) / 4) * blockBytes)];

    private static Span<Bgra32> Cropped(Span<Bgra32> dst, int w, int h, out Bgra32[] scratch)
    {
        int pw = (w + 3) & ~3, ph = (h + 3) & ~3;
        scratch = new Bgra32[pw * ph];
        return scratch;
    }

    private static void Uncrop(Bgra32[] padded, int w, int h, Span<Bgra32> dst)
    {
        int pw = (w + 3) & ~3;
        for (int y = 0; y < h; y++)
        {
            padded.AsSpan(y * pw, w).CopyTo(dst[(y * w)..]);
        }
    }

    private static Bgra32 From565(ushort v, bool swap)
    {
        byte a = (byte)(((v >> 11) & 31) * 255 / 31), g = (byte)(((v >> 5) & 63) * 255 / 63), b = (byte)((v & 31) * 255 / 31);
        return swap ? new Bgra32(a, g, b, 255) : new Bgra32(b, g, a, 255);
    }

    private static Bgra32 From4444(ushort v) =>
        new((byte)((v & 15) * 17), (byte)(((v >> 4) & 15) * 17), (byte)(((v >> 8) & 15) * 17), (byte)(((v >> 12) & 15) * 17));

    private static Bgra32 From5551(ushort v) =>
        new((byte)((v & 31) * 255 / 31), (byte)(((v >> 5) & 31) * 255 / 31), (byte)(((v >> 10) & 31) * 255 / 31), (v & 0x8000) != 0 ? (byte)255 : (byte)0);
}
