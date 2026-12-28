using System.Diagnostics.CodeAnalysis;
using OpenIGI.Core.Titles;
using OpenIGI.Game.Hosting;
using OpenIGI.Presentation;

namespace OpenIGI.Host.Titles;

/// <summary>The simulation and views resolved together for a client installation.</summary>
/// <param name="Simulation">The selected game's simulation factories.</param>
/// <param name="Presentation">The corresponding view factories.</param>
/// <param name="DataRoot">The installation root, or empty when the title has no installation.</param>
public sealed record TitleBinding(SimulationPackage Simulation, ITitlePresentationProvider Presentation, string DataRoot)
{
    /// <summary>Gets whether the installation contains this title's signature file.</summary>
    public bool IsInstalled => new GameProfile(Simulation.Title, DataRoot).IsInstalled;
}

/// <summary>The games a build can run, and where each of them is.</summary>
/// <remarks>
/// <para>
/// Implemented by the composition root, which is the only place allowed to name more than one title.
/// The host takes this rather than one title's pieces so that switching games at run time is the same
/// operation as starting in one — there is no second path that could get a different answer.
/// </para>
/// <para>
/// It is deliberately not a registry the host can add to. A title is a compile-time fact about which
/// content assemblies were linked, and discovering them by reflection would cost the AOT targets their
/// static call graph for a list that is three lines long.
/// </para>
/// </remarks>
public interface ITitleCatalog
{
    /// <summary>Gets every title this build can run, in the order a selector should list them.</summary>
    IReadOnlyList<GameTitle> Titles { get; }

    /// <summary>Resolves everything needed to run one title.</summary>
    /// <param name="title">The title to run.</param>
    /// <param name="binding">Receives the resolved services.</param>
    /// <returns><see langword="false"/> when this build has no implementation for that title.</returns>
    bool TryResolve(GameTitle title, [NotNullWhen(true)] out TitleBinding? binding);
}
