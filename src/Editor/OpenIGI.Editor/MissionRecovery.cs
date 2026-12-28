using System.Security.Cryptography;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Editor.Core.Projects;

namespace OpenIGI.Editor;

/// <summary>
/// Keeps a recovery copy of the open objects script on the timer and before the workspace lets it go.
/// Recovery never runs the project's save hooks or changes any mounted file.
/// </summary>
internal sealed class MissionRecovery(
    MissionAutosave files, string objects, MissionDocument document, ReadOnlyMemory<byte> savedImage, EditHistory history, IOpenIgiLogger logger)
{
    private byte[] _savedHash = SHA256.HashData(savedImage.Span);
    private byte[]? _lastHash;
    private bool _discarded;

    /// <summary>Allows fresh edits if the user discarded changes but the requested transition did not happen.</summary>
    public void OnEdit() => _discarded = false;

    /// <summary>Writes the current dirty document once, even if the host closes between timer ticks.</summary>
    public void Capture()
    {
        if (_discarded)
        {
            return;
        }

        try
        {
            // A surface or terrain edit also moves the history, but does not touch objects.qvm.
            byte[]? image = history.IsDirty ? document.ToImage() : null;
            byte[]? current = image is null ? null : SHA256.HashData(image);
            if (image is null || _savedHash.AsSpan().SequenceEqual(current))
            {
                if (_lastHash is not null)
                {
                    Clear();
                }
            }
            else if (!_lastHash.AsSpan().SequenceEqual(current))
            {
                files.Write(objects, image, DateTime.UtcNow);
                _lastHash = current;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException or OverflowException)
        {
            logger.Warning("Editor", $"The autosave copy could not be taken: {error.Message}");
        }
    }

    /// <summary>Keeps the new baseline after a successful project save.</summary>
    public void Saved(ReadOnlySpan<byte> image)
    {
        _savedHash = SHA256.HashData(image);
        Clear();
    }

    /// <summary>Clears the recovery copies and suppresses a final copy of explicitly discarded edits.</summary>
    public void Discard()
    {
        _discarded = true;
        Clear();
    }

    /// <summary>Clears the recovery copies after a save or when the user declines a previous session's recovery.</summary>
    public void Clear()
    {
        _lastHash = null;
        try
        {
            files.Clear(objects);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.Warning("Editor", $"The autosave copies could not be cleared: {error.Message}");
        }
    }

    /// <summary>Gets the latest recovery copy if it is newer than the project's last save.</summary>
    public (string File, DateTime TakenUtc)? Unsaved(string projectFile)
    {
        try
        {
            DateTime saved = File.Exists(projectFile) ? File.GetLastWriteTimeUtc(projectFile) : DateTime.MinValue;
            return files.Unsaved(objects, saved);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.Warning("Editor", $"The autosave copies could not be checked: {error.Message}");
            return null;
        }
    }
}
