using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Config;
using OpenIGI.Scripting.Qvm;

namespace OpenIGI.Host.Configuration;

/// <summary>
/// Reads and writes the game's settings and player profiles, always leaving the original installation
/// untouched.
/// </summary>
/// <remarks>
/// <para>
/// What the player accumulates — their profiles, their settings, their progress — is written to
/// <see cref="SettingsPaths"/>, not into the game folder. An installation may sit somewhere the player
/// cannot write, on a read-only mount, or be shared between several people with their own profiles, and
/// none of those work if the game saves next to its own data.
/// </para>
/// <para>
/// The client always writes <c>openigi-config.qvm</c>. A title can supply a compatible
/// <see cref="ITitleDataLayout.ProfileTemplate"/> to import on first run.
/// </para>
/// </remarks>
internal static class HostConfiguration
{
    /// <summary>The file OpenIGI keeps its own settings and profiles in.</summary>
    public const string FileName = "openigi-config.qvm";

    /// <summary>Gets the player's writable profile. Runs without player services never resolve it.</summary>
    public static string PlayerFile => SettingsPaths.GetFilePath(FileName);

    /// <summary>Imports the player's file, a legacy local copy, or the title's template, in that order.</summary>
    /// <param name="fileSystem">The installation's virtual file system.</param>
    /// <param name="layout">The active title's data layout.</param>
    /// <param name="logger">Reports read failures and migrations.</param>
    /// <param name="playerFile">The per-user file, or null to skip both personal copies.</param>
    public static GameConfig Load(VirtualFileSystem fileSystem, ITitleDataLayout layout, IOpenIgiLogger logger, string? playerFile)
    {
        GameConfig config = Read(fileSystem, layout.ProfileTemplate, logger, playerFile);

        if (config.EnsureProfile())
        {
            logger.Information("Config", $"No profiles were read; playing as {GameConfig.DefaultProfileName}.");
        }

        // Whichever file it came from: a new player's profiles are the retail file's, and those carry the
        // original's arrow keys. See GameConfig.MigrateControls.
        if (config.MigrateControls())
        {
            logger.Information(
                "Config",
                "Profiles never rebound were moved to the current default controls.");
        }

        return config;
    }

    private static GameConfig Read(VirtualFileSystem fileSystem, string? template, IOpenIgiLogger logger, string? playerFile)
    {
        if (playerFile is not null)
        {
            if (File.Exists(playerFile))
            {
                try
                {
                    return ConfigScript.Load(File.ReadAllBytes(playerFile), logger, playerFile);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or QvmFormatException)
                {
                    logger.Warning("Config", $"Could not read {playerFile}: {ex.Message}");
                }
            }

            // Early builds wrote personal profiles into the installation. Migrate them on the next save.
            if (ReadLocal(ConfigScript.OpenIgiPath) is { } legacy)
            {
                logger.Information("Config", $"Read {legacy.Profiles.Count} profile(s) from the installation. They move to {playerFile} on the next save.");
                return legacy;
            }
        }

        if (template is not null && ReadLocal(template) is { } imported)
        {
            return imported;
        }

        logger.Information("Config", "No shared profile found. Starting from the defaults.");
        return GameConfig.CreateDefault();

        GameConfig? ReadLocal(string path)
        {
            try
            {
                return fileSystem.Exists(path) ? ConfigScript.Load(fileSystem.ReadAllBytes(path), logger, path) : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or QvmFormatException)
            {
                logger.Warning("Config", $"Could not read {path}: {ex.Message}");
                return null;
            }
        }
    }

    /// <summary>Writes the configuration to the player's own file.</summary>
    /// <param name="configuration">The configuration to persist.</param>
    /// <param name="logger">The log the save is reported to.</param>
    public static void Save(GameConfig configuration, IOpenIgiLogger logger)
    {
        string path = PlayerFile;

        try
        {
            string? directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(path, ConfigScriptWriter.Write(configuration));
            logger.Information("Config", $"Saved {configuration.Profiles.Count} profile(s) to {path}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Warning("Config", $"Could not save the configuration: {ex.Message}");
        }
    }
}
