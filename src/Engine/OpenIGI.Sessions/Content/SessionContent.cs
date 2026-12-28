using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Level;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Titles;
using OpenIGI.Engine.Vfs;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Game.Multiplayer.Modes;
using OpenIGI.Game.World;
using OpenIGI.Host.Multiplayer;

namespace OpenIGI.Host.Content;

/// <summary>Game files used for both session synchronization and replay fingerprinting.</summary>
public static class SessionContent
{
    /// <summary>Gets the build identity shared by recorders, dedicated servers and verifiers.</summary>
    public static string BuildVersion { get; } = typeof(SessionContent).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
        .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion ?? "dev";

    /// <summary>Checks that the registered map has the compiled script clients can actually receive.</summary>
    /// <param name="resources">The installation and its effective content layers.</param>
    /// <param name="mission">The descriptor read from the mission catalogue.</param>
    /// <returns>Whether travel may be offered. A source-only example can still be opened in an editor.</returns>
    public static bool HasLevelScript(ResourceRegistry resources, MissionDescriptor mission)
    {
        ArgumentNullException.ThrowIfNull(resources);
        ArgumentNullException.ThrowIfNull(mission);
        string script = mission.MissionAliasTarget + LevelLoader.ObjectsScriptName;
        return resources.TryGetEntry(script, out _) || resources.FileSystem.Exists(script);
    }

    /// <summary>Checks a requested map against the same selection used for hosting and votes.</summary>
    /// <param name="resources">The installation and its effective content layers.</param>
    /// <param name="missions">The selected game's mission catalogue.</param>
    /// <param name="id">A campaign or multiplayer map.</param>
    /// <returns>Whether the game knows this map and has the compiled level script.</returns>
    public static bool CanHost(ResourceRegistry resources, IMissionCatalogue<MissionDescriptor> missions, int id)
    {
        ArgumentNullException.ThrowIfNull(missions);
        return missions.TryGet(id, out MissionDescriptor? selected) && selected is not null && HasLevelScript(resources, selected);
    }

    /// <summary>Lists the maps that can be hosted, in the order supplied by the game.</summary>
    /// <param name="resources">The installation and its effective content layers.</param>
    /// <param name="missions">The selected game's mission catalogue.</param>
    /// <param name="strings">The optional title strings.</param>
    /// <returns>Map identifiers and any available localized names.</returns>
    public static IReadOnlyList<(int Id, string Name)> Maps(
        ResourceRegistry resources, IMissionCatalogue<MissionDescriptor> missions, MenuStringTable? strings)
    {
        ArgumentNullException.ThrowIfNull(missions);
        return [.. missions.InCampaignOrder().Where(m => HasLevelScript(resources, m))
            .Select(m => (m.Id, strings?.Get(m.Name) is { } text && text != m.Name ? text : string.Empty))];
    }

    /// <summary>Builds the file rules for one title and its mission catalogue.</summary>
    public static GameplayFileRules Rules(GameplayFileLayout layout, IMissionCatalogue<MissionDescriptor>? missions) =>
        new(layout, map => MapFolders(missions, map));

    /// <summary>Hashes the local installation without any temporary network pins.</summary>
    public static SessionFileList Files(VirtualFileSystem files, GameplayFileRules rules, int missionId)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return rules.Build(
            missionId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            new HostSessionFiles(files, () => rules, withoutPins: true));
    }

    /// <summary>Checks for a title-supplied, modded or packaged arena layout.</summary>
    public static bool HasArena(VirtualFileSystem files, string title, int mission)
    {
        ArgumentNullException.ThrowIfNull(files);
        string map = mission.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (files.TryOpenRead(MpLayout.ContentPath(title, map), out Stream? stream))
        {
            stream.Dispose();
            return true;
        }

        return File.Exists(ShippedLayout(title, map));
    }

    /// <summary>Reads the highest-priority arena definition, falling back to the packaged file.</summary>
    public static MpLayout? ArenaLayout(VirtualFileSystem files, string title, string map, IOpenIgiLogger logger)
    {
        ArgumentNullException.ThrowIfNull(files);
        string name = MpLayout.ContentPath(title, map);
        string? json = null;
        if (files.TryOpenRead(name, out Stream? stream))
        {
            using StreamReader reader = new(stream);
            json = reader.ReadToEnd();
        }
        else if (ShippedLayout(title, map) is { } shipped && File.Exists(shipped))
        {
            json = File.ReadAllText(shipped);
        }

        if (json is null)
        {
            logger.Information("Session", $"No layout for {title} map {map}; the level's own start is used.");
            return null;
        }

        MpLayout? layout = MpLayout.Parse(json, out string? problem);
        if (layout is null)
        {
            logger.Warning("Session", $"The layout {name} can't be played: {problem}.");
        }

        return layout;
    }

    private static string ShippedLayout(string title, string map) =>
        Path.Combine(AppContext.BaseDirectory, "Assets", "multiplayer", title, $"{map}.json");

    private static IReadOnlyList<string>? MapFolders(IMissionCatalogue<MissionDescriptor>? missions, string map)
    {
        if (missions is null
            || !int.TryParse(map, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int id)
            || !missions.TryGet(id, out MissionDescriptor? mission)
            || mission is null)
        {
            return null;
        }

        return [.. new[] { mission.MissionDirectory, mission.CommonPackDirectory, mission.LevelPackDirectory }
            .Where(static d => !string.IsNullOrWhiteSpace(d))
            .Select(static d => GameplayFiles.Normalize(d).TrimEnd('/'))
            .Where(static d => d.Length > 0 && GameplayFiles.IsSafePath(d))
            .Distinct(StringComparer.Ordinal)];
    }
}
