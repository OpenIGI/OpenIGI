using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Resources;
using OpenIGI.Game;
using OpenIGI.Game.World;

namespace OpenIGI.Host;

/// <summary>The language the game's text is read in, and changing it while the game runs.</summary>
/// <remarks>
/// <para>
/// Every language is a folder of archives whose keys carry the language's name (<see cref="LanguageCVars"/>), so a language is
/// changed by unregistering one folder's archives and registering another's, and pointing the string table at the new name.
/// Nothing is rebuilt: the menus, the campaign list and a mission's computer all look their keys up as they draw.
/// </para>
/// <para>
/// Two registries can be holding the text: the title's, which the menus' string table reads, and the played mission's, which a
/// menu backdrop brought with it when it was promoted. A backdrop built before the change was built with the old language's
/// archives, so a promotion mounts the current one into it too (<see cref="MountLanguage(ResourceRegistry)"/>).
/// </para>
/// </remarks>
public sealed partial class GameHost
{
    // The registry the menus' string table reads, the title's own.
    private ResourceRegistry? _textResources;

    // Set when the language setting changes; taken up between frames.
    private bool _languageChanged;

    /// <summary>Takes up a change of language at the next frame boundary.</summary>
    private void WatchLanguage() => WhenChanged(LanguageCVars.Language, () => _languageChanged = true);

    /// <summary>Reads the chosen language's archives and mounts them in the title's registry, for the menus' string table.</summary>
    /// <remarks>
    /// The bytes are kept as the session's archives, which every backdrop registers, so a mission promoted from the menu reads
    /// the same language.
    /// </remarks>
    private void MountLanguage()
    {
        // An installation without the chosen language reads its English rather than a screen of placeholders.
        string language = LanguageCVars.Directory;
        if (!_fileSystem.Exists(MenuStringTable.GetArchiveName(language)))
        {
            _logger.Warning(TitleLogCategory, $"No '{language}' text in this installation; using {MenuStringTable.DefaultLanguageDirectory}.");
            language = MenuStringTable.DefaultLanguageDirectory;
        }

        _sessionArchives.Clear();
        foreach (string archive in LanguageArchives(language))
        {
            if (ReadLanguageArchive(archive) is { } bytes)
            {
                _sessionArchives[archive] = bytes;
            }
        }

        MountLanguage(_textResources!);
        _menuStrings!.LanguageDirectory = language;
    }

    /// <summary>Mounts the language the saved settings chose, where the title's archives were mounted before they were read.</summary>
    /// <remarks>
    /// The title's archives are mounted before the settings load, in the default language, and the change the load makes is
    /// not heard: nothing watches the setting yet. A player who had chosen another language read the menus in English, and
    /// I.G.I. 2, which asks for its in-game text under the chosen language's name (<c>usa/OBJ_2_COMPLETE</c> on the local device), showed
    /// every objective, message and subtitle as its bare key.
    /// </remarks>
    private void MountSavedLanguage()
    {
        if (_menuStrings is not null && !string.Equals(_menuStrings.LanguageDirectory, LanguageCVars.Directory, StringComparison.Ordinal))
        {
            MountLanguage();
        }
    }

    /// <summary>Puts the session's language archives into a registry in place of any other language's.</summary>
    /// <param name="registry">The registry.</param>
    private void MountLanguage(ResourceRegistry registry)
    {
        foreach (string language in MenuStringTable.LanguageNames)
        {
            foreach (string archive in LanguageArchives(language))
            {
                registry.Free(archive);
            }
        }

        foreach ((string archive, byte[] bytes) in _sessionArchives)
        {
            registry.Register(archive, bytes);
        }
    }

    /// <summary>Changes the language between frames, after the setting changed.</summary>
    /// <param name="state">The frame loop's state, for the shell's campaign list.</param>
    private void ApplyLanguageIfDue(FrameLoopState state)
    {
        if (!_languageChanged)
        {
            return;
        }

        _languageChanged = false;
        MountLanguage();

        // A mission in play reads its text from the registry its backdrop brought.
        if (!ReferenceEquals(_resources, _textResources))
        {
            MountLanguage(_resources);
        }

        // Backdrops built from here on carry the new archives; one built before is put right as it is promoted.
        RebuildPreviewContext();
        if (state.Shell?.Context is { } shell)
        {
            shell.Missions = ShellMissions();
        }

        _logger.Information(TitleLogCategory, $"Text is now read in '{_menuStrings?.LanguageDirectory}'.");
    }

    // A language archive whole: a content layer's copy first (an editor project's or a mod's, which adds the names of the
    // missions it makes), else the installation's. Its entries are context strings, which the overrides' per-entry index does
    // not carry, so the archive is taken as one file.
    private byte[]? ReadLanguageArchive(string archive)
    {
        string relative = archive[(archive.IndexOf(':', StringComparison.Ordinal) + 1)..].TrimStart('/');
        if (!_overrides.Bypassed && _overrides.TryReadFile(relative, out ReadOnlyMemory<byte> layered))
        {
            return layered.ToArray();
        }

        return _fileSystem.Exists(archive) ? _fileSystem.ReadAllBytes(archive) : null;
    }

    // The archives a language's text is in, for the title running now.
    private IEnumerable<string> LanguageArchives(string language) =>
        [
            MenuStringTable.GetArchiveName(language),
            MenuStringTable.GetMissionArchiveName(language),
            .. _titleRuntime.Layout.StringArchives(language),
        ];
}
