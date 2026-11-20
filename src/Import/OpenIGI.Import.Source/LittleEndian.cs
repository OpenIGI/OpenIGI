using System.Buffers.Binary;
using System.Text;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Source;

/// <summary>The little-endian reads Source's binary files are made of, each at the start of the span it is given.</summary>
internal static class LittleEndian
{
    /// <summary>Reads three floats as a point.</summary>
    /// <param name="r">The bytes.</param>
    /// <returns>The point.</returns>
    public static Vector3d V(ReadOnlySpan<byte> r) => new(F(r), F(r[4..]), F(r[8..]));

    /// <summary>Reads a float.</summary>
    /// <param name="r">The bytes.</param>
    /// <returns>The float.</returns>
    public static float F(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadSingleLittleEndian(r);

    /// <summary>Reads a 32-bit integer.</summary>
    /// <param name="r">The bytes.</param>
    /// <returns>The integer.</returns>
    public static int I(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadInt32LittleEndian(r);

    /// <summary>Reads a 16-bit integer.</summary>
    /// <param name="r">The bytes.</param>
    /// <returns>The integer.</returns>
    public static short S(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadInt16LittleEndian(r);

    /// <summary>Reads an unsigned 16-bit integer.</summary>
    /// <param name="r">The bytes.</param>
    /// <returns>The integer.</returns>
    public static ushort U(ReadOnlySpan<byte> r) => BinaryPrimitives.ReadUInt16LittleEndian(r);

    /// <summary>Reads a zero-ended ASCII string.</summary>
    /// <param name="data">The file.</param>
    /// <param name="at">Where the string starts.</param>
    /// <returns>The string; empty when <paramref name="at"/> is outside the file.</returns>
    public static string Text(ReadOnlySpan<byte> data, int at)
    {
        if (at < 0 || at >= data.Length)
        {
            return string.Empty;
        }

        int end = data[at..].IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? data[at..] : data.Slice(at, end));
    }

    /// <summary>Gets whether a range lies inside a file.</summary>
    /// <param name="data">The file.</param>
    /// <param name="at">The range's start.</param>
    /// <param name="length">Its length.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool Holds(ReadOnlySpan<byte> data, long at, long length) => at >= 0 && length >= 0 && at + length <= data.Length;
}
