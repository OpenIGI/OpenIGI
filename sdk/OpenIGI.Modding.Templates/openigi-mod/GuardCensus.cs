using OpenIGI.Core.Diagnostics;
using OpenIGI.Modding;

namespace MyMod;

/// <summary>Counts placed soldier tasks before either game starts its guard AI.</summary>
public sealed class GuardCensus : IOpenIgiMod
{
    /// <inheritdoc/>
    public void Configure(IModBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.BeforeAI($"{builder.Manifest.Id}.Count", build =>
        {
            // Count the level's placements, including soldier variants. Some may start dead or inactive.
            int count = build.Root.Descendants().Count(static task =>
                task.HasType && task.Type.Name.StartsWith("HumanSoldier", StringComparison.Ordinal));
            build.Logger.Information("Mods", $"{builder.Title.Id} placed {count} soldier tasks.");
        });
    }
}
