using System.Text;
using OpenIGI.Editor.Automation;
using OpenIGI.Editor.Automation.Director;
using OpenIGI.Host.Editor;
using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Editor;

/// <summary>The Director: the assistant that builds missions with the editor's own tools, and the key it runs with.</summary>
internal sealed partial class EditorSession
{
    private static readonly HttpClient DirectorHttp = new() { Timeout = TimeSpan.FromMinutes(15) };
    private DirectorSession? _director;
    private string? _directorKey;
    private bool _directorKeyRead;

    /// <summary>Gets how secrets are sealed (see <see cref="EditorFactory.Secrets"/>).</summary>
    internal (Func<byte[], byte[]> Seal, Func<byte[], byte[]?> Open)? Secrets { get; init; }

    private static string DirectorKeyPath => Path.Combine(SettingsPaths.GetUserDirectory(), "editor", "director.key");

    private bool HasDirectorKey => DirectorKey is not null;

    // The Director, made once there is a key; a new model or effort setting starts the next conversation on it.
    private DirectorSession? Director
    {
        get
        {
            if (DirectorKey is not { } key)
            {
                return null;
            }

            string model = EditorCVars.DirectorModel.Value is { Length: > 0 } chosen ? chosen : MessagesSettings.DefaultModel;
            string effort = EditorCVars.DirectorEffort.Value is { Length: > 0 } e ? e : "high";
            if (_director is null || (_director.ProviderName != model && !_director.IsBusy))
            {
                MessagesProvider provider = new(DirectorHttp, new MessagesSettings(model, key) { Effort = effort });
                _director = new DirectorSession(provider, Toolbox, DirectorInstructions);
            }

            return _director;
        }
    }

    private static string DirectorInstructions =>
        $"""
        You are the Director inside the OpenIGI mission editor. You build and change missions, multiplayer maps and cutscenes by
        calling the editor's tools; the user watches the editor while you work. Each tool call is one undoable step in the editor's
        History. Work the way a level designer does: look first (mission_info, view_overhead, objects_find), plan briefly, build in
        passes, then check your work (validate, view tools, cutscene_preview, mp_analyze, play tools) and fix what you find. Say what
        you did in a few sentences at the end, not before every call. Ask the user only when a choice really is theirs.

        {AutomationServer.Instructions}

        {DesignLibrary.Guide("conventions")}
        """;

    private string? DirectorKey
    {
        get
        {
            if (!_directorKeyRead)
            {
                _directorKeyRead = true;
                _directorKey = ReadDirectorKey();
            }

            return _directorKey;
        }
    }

    private string? ReadDirectorKey()
    {
        try
        {
            if (!File.Exists(DirectorKeyPath))
            {
                return null;
            }

            byte[] stored = File.ReadAllBytes(DirectorKeyPath);
            byte[]? plain = Secrets is { } secrets ? secrets.Open(stored) : stored;
            return plain is null ? null : Encoding.UTF8.GetString(plain).Trim() is { Length: > 0 } key ? key : null;
        }
        catch (IOException error)
        {
            _host.Logger.Warning(AutomationToolbox.LogCategory, $"Could not read the Director's key: {error.Message}");
            return null;
        }
    }

    private void SetDirectorKey(string key)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DirectorKeyPath)!);
            byte[] plain = Encoding.UTF8.GetBytes(key);
            File.WriteAllBytes(DirectorKeyPath, Secrets is { } secrets ? secrets.Seal(plain) : plain);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(DirectorKeyPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }

            _directorKey = key;
            _directorKeyRead = true;
            _director?.Stop();
            _director = null;
            Notify("The Director's key is kept, sealed for your user.", isError: false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Notify($"Could not keep the key: {error.Message}", isError: true);
        }
    }
}
