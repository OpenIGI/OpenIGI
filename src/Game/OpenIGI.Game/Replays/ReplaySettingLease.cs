using OpenIGI.Core.Configuration;
using OpenIGI.Core.Diagnostics;

namespace OpenIGI.Game.Replays;

/// <summary>Applies only replay-authorized settings and restores their previous values on every exit.</summary>
public sealed class ReplaySettingLease(IOpenIgiLogger logger) : IDisposable
{
    private readonly List<(ICVar Variable, string Value)> _saved = [];

    /// <summary>Applies the settings for an input tape, including compatibility defaults.</summary>
    public void Apply(ReplayHeader header) => Apply(ReplaySettings.ForPlayback(header));

    /// <summary>Applies an ordered set of simulation settings.</summary>
    public void Apply(IReadOnlyList<(string Name, string Value)> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        foreach ((string name, string value) in settings)
        {
            Apply(name, value);
        }
    }

    /// <summary>Applies one authorized variable, remembering the value it had before playback.</summary>
    public void Apply(string name, string value)
    {
        if (!CVarRegistry.Default.TryGet(name, out ICVar? variable) || (variable.Flags & CVarOptions.Simulation) == 0)
        {
            logger.Warning("Replays", $"Ignoring unknown or non-simulation setting '{name}'.");
            return;
        }

        if (!_saved.Exists(kept => ReferenceEquals(kept.Variable, variable)))
        {
            _saved.Add((variable, variable.ValueText));
        }

        if (!variable.TrySetText(value, out string? reason))
        {
            logger.Warning("Replays", $"Cannot apply {name} {value}. {reason}");
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        for (int i = _saved.Count - 1; i >= 0; i--)
        {
            (ICVar variable, string value) = _saved[i];
            if (!variable.TrySetText(value, out string? reason))
            {
                logger.Warning("Replays", $"Cannot restore {variable.Name}. {reason}");
            }
        }
        _saved.Clear();
    }
}
