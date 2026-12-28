using System.Diagnostics.CodeAnalysis;
using OpenIGI.Core.Titles;
using OpenIGI.Engine.Titles;
using OpenIGI.Game.Hosting;
using OpenIGI.Presentation;

namespace OpenIGI.Host.Titles;

/// <summary>A client supplies presentation separately from the game's simulation.</summary>
/// <param name="Simulation">The package shared with the server and offline tools.</param>
/// <param name="Presentation">Factories for the client views.</param>
public sealed record TitlePackage(SimulationPackage Simulation, ITitlePresentationProvider Presentation)
{
    /// <summary>Gets the title.</summary>
    public GameTitle Title => Simulation.Title;

    /// <summary>Returns a package with the same factories and an extended content runtime.</summary>
    /// <param name="runtime">The runtime extended by the active mods.</param>
    /// <returns>The package to register for the client.</returns>
    public TitlePackage WithRuntime(IGameTitleRuntime runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        if (runtime.Title != Title)
        {
            throw new ArgumentException("An extended runtime must belong to the same game.", nameof(runtime));
        }

        return this with { Simulation = Simulation with { Runtime = runtime } };
    }

    /// <summary>Binds the package to an installation.</summary>
    /// <param name="dataRoot">The installation's data root.</param>
    /// <returns>The binding.</returns>
    public TitleBinding Bind(string dataRoot) => new(Simulation, Presentation, dataRoot);
}

/// <summary>The titles this build can play, in the order they are offered; a mod adds a title or replaces one here.</summary>
/// <remarks>Registration is explicit, with no reflection, so the list is the same under NativeAOT.</remarks>
public sealed class TitleRegistry
{
    private readonly List<TitlePackage> _packages = [];

    /// <summary>Gets the packages, in the order they were registered.</summary>
    public IReadOnlyList<TitlePackage> Packages => _packages;

    /// <summary>Adds a title.</summary>
    /// <param name="package">The title's package.</param>
    /// <returns>This registry.</returns>
    /// <exception cref="ArgumentException">A title of the same id is registered already.</exception>
    public TitleRegistry Register(TitlePackage package)
    {
        ArgumentNullException.ThrowIfNull(package);
        if (IndexOf(package.Title.Id) >= 0)
        {
            throw new ArgumentException($"A title '{package.Title.Id}' is registered already.", nameof(package));
        }

        _packages.Add(package);
        return this;
    }

    /// <summary>Replaces a registered title's package, keeping its place.</summary>
    /// <param name="package">The new package, whose title's id names the one it replaces.</param>
    /// <returns>This registry.</returns>
    /// <exception cref="KeyNotFoundException">No title of that id is registered.</exception>
    public TitleRegistry Replace(TitlePackage package)
    {
        ArgumentNullException.ThrowIfNull(package);
        int index = IndexOf(package.Title.Id);
        if (index < 0)
        {
            throw new KeyNotFoundException($"No title '{package.Title.Id}' is registered.");
        }

        _packages[index] = package;
        return this;
    }

    /// <summary>Finds a title's package by its id, ignoring case and surrounding space.</summary>
    /// <param name="id">The title's id.</param>
    /// <param name="package">The package, when found.</param>
    /// <returns>Whether it was found.</returns>
    public bool TryGet(string? id, [NotNullWhen(true)] out TitlePackage? package)
    {
        int index = string.IsNullOrWhiteSpace(id) ? -1 : IndexOf(id.Trim());
        package = index < 0 ? null : _packages[index];
        return package is not null;
    }

    /// <summary>Finds a title's package.</summary>
    /// <param name="title">The title.</param>
    /// <param name="package">The package, when found.</param>
    /// <returns>Whether it was found.</returns>
    public bool TryGet(GameTitle title, [NotNullWhen(true)] out TitlePackage? package)
    {
        ArgumentNullException.ThrowIfNull(title);
        package = _packages.Find(p => p.Title == title);
        return package is not null;
    }

    /// <summary>Gets a title's package.</summary>
    /// <param name="title">The title.</param>
    /// <returns>The package.</returns>
    /// <exception cref="ArgumentException">This build has no such title.</exception>
    public TitlePackage Get(GameTitle title) =>
        TryGet(title, out TitlePackage? package)
            ? package
            : throw new ArgumentException($"This build has no title '{title.Id}'.", nameof(title));

    private int IndexOf(string id) =>
        _packages.FindIndex(p => string.Equals(p.Title.Id, id, StringComparison.OrdinalIgnoreCase));
}
