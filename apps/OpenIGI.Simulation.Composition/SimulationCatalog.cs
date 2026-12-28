using System.Diagnostics.CodeAnalysis;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1;
using OpenIGI.Game.Igi2;

namespace OpenIGI.Simulation.Composition;

/// <summary>Gameplay available to the client, dedicated server and offline tools, in selection order.</summary>
public static class SimulationCatalog
{
    /// <summary>Gets Project I.G.I. gameplay.</summary>
    public static SimulationPackage Igi1 { get; } = new Igi1Runtime().CreatePackage();

    /// <summary>Gets I.G.I. 2 gameplay.</summary>
    public static SimulationPackage Igi2 { get; } = new Igi2Runtime().CreatePackage();

    /// <summary>Gets the games linked into this build.</summary>
    public static IReadOnlyList<SimulationPackage> All { get; } = [Igi1, Igi2];

    /// <summary>Finds a game by its stable identifier.</summary>
    /// <param name="id">The selected game.</param>
    /// <param name="package">Receives its gameplay package.</param>
    /// <returns>Whether this build includes the game.</returns>
    public static bool TryResolve(string? id, [NotNullWhen(true)] out SimulationPackage? package)
    {
        string? key = id?.Trim();
        package = All.FirstOrDefault(p => p.Title.Id.Equals(key, StringComparison.OrdinalIgnoreCase));
        return package is not null;
    }
}
