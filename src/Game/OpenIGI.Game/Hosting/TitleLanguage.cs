using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Hosting;

/// <summary>Localized strings used by mission scripts, objective text, saved games and menus.</summary>
public static class TitleLanguage
{
    /// <summary>Resolves the requested language against one installation, with content layers taking priority.</summary>
    public static string Load(
        ResourceRegistry resources,
        ITitleDataLayout layout,
        Dictionary<string, byte[]> archives,
        IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(archives);
        ArgumentNullException.ThrowIfNull(layout);
        string language = LanguageCVars.Directory;
        if (!resources.FileSystem.Exists(MenuStringTable.GetArchiveName(language)))
        {
            logger.Warning("Title", $"No '{language}' text in this installation. Using {MenuStringTable.DefaultLanguageDirectory}.");
            language = MenuStringTable.DefaultLanguageDirectory;
        }

        archives.Clear();
        foreach (string archive in Names(layout, language))
        {
            string relative = archive[(archive.IndexOf(':', StringComparison.Ordinal) + 1)..].TrimStart('/');
            if (resources.Overrides is { Bypassed: false } layers && layers.TryReadFile(relative, out ReadOnlyMemory<byte> bytes))
            {
                archives[archive] = bytes.ToArray();
            }
            else if (resources.FileSystem.Exists(archive))
            {
                archives[archive] = resources.FileSystem.ReadAllBytes(archive);
            }
        }

        Mount(resources, layout, archives);
        return language;
    }

    /// <summary>Replaces all former language entries, including those in an adopted preview.</summary>
    public static void Mount(ResourceRegistry resources, ITitleDataLayout layout, IReadOnlyDictionary<string, byte[]> archives)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(archives);
        foreach (string language in MenuStringTable.LanguageNames)
        {
            foreach (string archive in Names(layout, language))
            {
                resources.Free(archive);
            }
        }
        foreach ((string archive, byte[] bytes) in archives)
        {
            resources.Register(archive, bytes);
        }
    }

    private static IEnumerable<string> Names(ITitleDataLayout layout, string language) =>
        [
            MenuStringTable.GetArchiveName(language),
            MenuStringTable.GetMissionArchiveName(language),
            .. layout.StringArchives(language),
        ];
}
