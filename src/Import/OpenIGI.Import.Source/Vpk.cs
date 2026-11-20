using System.Buffers.Binary;
using System.Text;

namespace OpenIGI.Import.Source;

/// <summary>
/// A Source engine package (<c>.vpk</c>, versions 1 and 2): a directory file naming every file, its data in numbered archives
/// beside it (<c>name_000.vpk</c>, …) or after the directory itself.
/// </summary>
/// <remarks>
/// <para>
/// The directory: a <c>0x55AA1234</c> signature, a version, the tree's size (and four more section sizes in version 2), then
/// the tree -- extensions, then paths under each, then file names under each, every list ended by an empty string; each file
/// a CRC, a count of preload bytes, an archive index, an offset and a length, <c>0xFFFF</c>, then its preload bytes. An
/// archive index of <c>0x7FFF</c> means the data follows the directory's tree.
/// </para>
/// <para>Paths are looked up as the engine does: lower case, forward slashes. Archives are opened when first read.</para>
/// </remarks>
internal sealed class Vpk : IDisposable
{
    private const uint Signature = 0x55AA1234;
    private const ushort InDirectory = 0x7FFF;

    private readonly string _directoryPath;
    private readonly Dictionary<string, Entry> _files = new(StringComparer.Ordinal);
    private readonly Dictionary<int, FileStream> _archives = [];
    private readonly long _dataStart;

    private Vpk(string directoryPath, long dataStart)
    {
        _directoryPath = directoryPath;
        _dataStart = dataStart;
    }

    /// <summary>Gets how many files it holds.</summary>
    public int Count => _files.Count;

    /// <summary>Opens a package by its directory file.</summary>
    /// <param name="directoryPath">The <c>_dir.vpk</c>.</param>
    /// <returns>The package, or <see langword="null"/> when the file is not one.</returns>
    public static Vpk? Open(string directoryPath)
    {
        byte[] head = File.ReadAllBytes(directoryPath);
        ReadOnlySpan<byte> span = head;
        if (span.Length < 12 || BinaryPrimitives.ReadUInt32LittleEndian(span) != Signature)
        {
            return null;
        }

        uint version = BinaryPrimitives.ReadUInt32LittleEndian(span[4..]);
        int treeSize = BinaryPrimitives.ReadInt32LittleEndian(span[8..]);
        int headerSize = version switch { 1 => 12, 2 => 28, _ => -1 };
        if (headerSize < 0 || headerSize + treeSize > span.Length)
        {
            return null;
        }

        Vpk vpk = new(directoryPath, headerSize + treeSize);
        int at = headerSize, end = headerSize + treeSize;
        while (at < end)
        {
            string extension = Text(span, ref at);
            if (extension.Length == 0)
            {
                break;
            }

            while (at < end)
            {
                string path = Text(span, ref at);
                if (path.Length == 0)
                {
                    break;
                }

                while (at < end)
                {
                    string name = Text(span, ref at);
                    if (name.Length == 0)
                    {
                        break;
                    }

                    ushort preload = BinaryPrimitives.ReadUInt16LittleEndian(span[(at + 4)..]);
                    ushort archive = BinaryPrimitives.ReadUInt16LittleEndian(span[(at + 6)..]);
                    uint offset = BinaryPrimitives.ReadUInt32LittleEndian(span[(at + 8)..]);
                    uint length = BinaryPrimitives.ReadUInt32LittleEndian(span[(at + 12)..]);
                    at += 18;
                    ReadOnlyMemory<byte> preloaded = head.AsMemory(at, preload);
                    at += preload;
                    string full = (path.Trim() is "" or " " ? string.Empty : path + "/") + name + "." + extension;
                    vpk._files[Key(full)] = new Entry(archive, offset, length, preloaded);
                }
            }
        }

        return vpk;
    }

    /// <summary>Gets whether it holds a file.</summary>
    /// <param name="path">The file, relative to the game folder.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool Has(string path) => _files.ContainsKey(Key(path));

    /// <summary>Reads a file.</summary>
    /// <param name="path">The file, relative to the game folder.</param>
    /// <returns>Its bytes, or <see langword="null"/> when the package does not hold it or its archive is missing.</returns>
    public byte[]? Read(string path)
    {
        if (!_files.TryGetValue(Key(path), out Entry entry))
        {
            return null;
        }

        byte[] bytes = new byte[entry.Preload.Length + entry.Length];
        entry.Preload.Span.CopyTo(bytes);
        if (entry.Length == 0)
        {
            return bytes;
        }

        FileStream? stream = Archive(entry.Archive);
        if (stream is null)
        {
            return null;
        }

        lock (stream)
        {
            stream.Position = (entry.Archive == InDirectory ? _dataStart : 0) + entry.Offset;
            stream.ReadExactly(bytes, entry.Preload.Length, (int)entry.Length);
        }

        return bytes;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (FileStream stream in _archives.Values)
        {
            stream.Dispose();
        }

        _archives.Clear();
    }

    private FileStream? Archive(ushort index)
    {
        lock (_archives)
        {
            if (_archives.TryGetValue(index, out FileStream? open))
            {
                return open;
            }

            string path = index == InDirectory
                ? _directoryPath
                : _directoryPath[..^"_dir.vpk".Length] + "_" + index.ToString("000", System.Globalization.CultureInfo.InvariantCulture) + ".vpk";
            if (!File.Exists(path))
            {
                return null;
            }

            FileStream stream = File.OpenRead(path);
            _archives.Add(index, stream);
            return stream;
        }
    }

    private static string Key(string path) => path.Replace('\\', '/').TrimStart('/').ToLowerInvariant();

    private static string Text(ReadOnlySpan<byte> span, ref int at)
    {
        int end = span[at..].IndexOf((byte)0);
        if (end < 0)
        {
            at = span.Length;
            return string.Empty;
        }

        string text = Encoding.UTF8.GetString(span.Slice(at, end));
        at += end + 1;
        return text;
    }

    private readonly record struct Entry(ushort Archive, uint Offset, uint Length, ReadOnlyMemory<byte> Preload);
}
