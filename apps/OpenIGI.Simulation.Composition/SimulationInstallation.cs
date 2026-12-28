using System.Diagnostics.CodeAnalysis;
using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Resources;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Multiplayer;
using OpenIGI.Host.Content;

namespace OpenIGI.Simulation.Composition;

/// <summary>Resolves installation data for command-line sessions, including guest content from an installed second game.</summary>
public static class SimulationInstallation
{
    /// <summary>Opens the title using the same ordered layers as the desktop client.</summary>
    public static SimulationSession Open(
        SimulationPackage package,
        string gamePath,
        IOpenIgiLogger logger,
        SimulationSettings? settings = null,
        IContentLayerOptions? options = null,
        bool online = false)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(logger);
        Game.Generated.CVarRegistrations.RegisterAll();
        settings ??= new SimulationSettings();
        ServiceCatalog seed = settings.Services is { } template ? new ServiceCatalog(template) : new ServiceCatalog();
        seed.GetOrProvide<ITitleDataLocator>(() => new InstalledGames(package.Title, gamePath));
        ResourceOverrides layers = settings.Overrides ?? new ResourceOverrides(
            ContentLayers.Resolve(package.Title.Id, gamePath, options ?? EmptyOptions.Instance, logger, package.Runtime.ContentFolders),
            logger);
        if (online)
        {
            GameplayFileRules rules = SessionContent.Rules(package.GameplayFiles, missions: null);
            layers.Withheld = rules.IsGameplay;
        }
        layers.Rescan();

        return new SimulationSession(package, gamePath, settings with { Services = seed, Overrides = layers }, logger);
    }

    /// <summary>Locates the requested game, checking the configured variable before automatic discovery.</summary>
    public static string[] Installs(GameTitle title, string? named = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        named ??= Environment.GetEnvironmentVariable(title.GamePathVariable);
        return named is { Length: > 0 }
            ? [.. named.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(Directory.Exists)]
            : [.. GameInstalls.Find(title)];
    }

    /// <summary>Finds the first data root with a compiled level the caller can play.</summary>
    /// <param name="package">The game that reads the data.</param>
    /// <param name="roots">Candidate data directories, in preference order.</param>
    /// <param name="logger">Reports unreadable installations.</param>
    /// <param name="mission">A required mission, or zero to accept any playable map.</param>
    /// <param name="settings">Session options.</param>
    /// <param name="options">Content layer options.</param>
    /// <param name="online">Whether to withhold gameplay overrides.</param>
    /// <returns>The caller's session, or <see langword="null"/> if no candidate can play.</returns>
    public static SimulationSession? OpenPlayable(
        SimulationPackage package,
        IEnumerable<string> roots,
        IOpenIgiLogger logger,
        int mission = 0,
        SimulationSettings? settings = null,
        IContentLayerOptions? options = null,
        bool online = false)
    {
        ArgumentNullException.ThrowIfNull(roots);
        ArgumentNullException.ThrowIfNull(logger);
        foreach (string root in roots)
        {
            SimulationSession? candidate = null;
            try
            {
                candidate = Open(package, root, logger, settings, options, online);
                bool available = mission > 0
                    ? SessionContent.CanHost(candidate.Resources, candidate.Missions, mission)
                    : candidate.Missions.InCampaignOrder().Any(map => SessionContent.HasLevelScript(candidate.Resources, map));
                if (available)
                {
                    return candidate;
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or EngineFatalException)
            {
                logger.Warning("Installation", $"Skipping '{root}': {ex.Message}");
            }
            candidate?.Dispose();
        }
        return null;
    }

    private sealed class InstalledGames(GameTitle active, string path) : ITitleDataLocator
    {
        public bool TryGetDataRoot(GameTitle title, [NotNullWhen(true)] out string? dataRoot)
        {
            dataRoot = active == title ? path : Installs(title).FirstOrDefault();
            return dataRoot is not null && File.Exists(Path.Combine(dataRoot, title.SignatureFile));
        }
    }

    private sealed class EmptyOptions : IContentLayerOptions
    {
        internal static EmptyOptions Instance { get; } = new();
        public string? ContentProfilePath => null;
        public IReadOnlyList<string> ContentDirectories => [];
    }
}
