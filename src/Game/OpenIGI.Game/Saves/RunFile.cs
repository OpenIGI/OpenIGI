using OpenIGI.Core.IO;

namespace OpenIGI.Game.Saves;

/// <summary>
/// One file a run in progress is kept in between sessions -- a roguelite run's, a hardcore run's: read, written whole, or let go.
/// A file that cannot be read or written leaves the run to this session alone rather than throwing.
/// </summary>
/// <param name="path">The file.</param>
public sealed class RunFile(string path)
{
    /// <summary>Gets the file.</summary>
    public string Path { get; } = path ?? throw new ArgumentNullException(nameof(path));

    /// <summary>Reads what the file holds.</summary>
    /// <returns>Its text, or <see langword="null"/> where there is none or it cannot be read.</returns>
    public string? Read()
    {
        try
        {
            return File.Exists(Path) ? File.ReadAllText(Path) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Writes the file whole, in place of what it held.</summary>
    /// <param name="text">What it is to hold.</param>
    /// <returns>Whether it was written.</returns>
    public bool Write(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path) ?? ".");
            AtomicFile.WriteAllText(Path, text);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Lets the file go.</summary>
    /// <returns>Whether it is gone.</returns>
    public bool Clear()
    {
        try
        {
            File.Delete(Path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
