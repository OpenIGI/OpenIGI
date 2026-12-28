namespace OpenIGI.Game.World;

/// <summary>Resolves each authored mesh to its strongest fixture for collision and light switching.</summary>
public sealed class LampFixtureIndex
{
    private readonly Dictionary<string, int> _byPlacement = new(StringComparer.Ordinal);

    /// <summary>Indexes the fixture list in proposal order, strongest first.</summary>
    /// <param name="fixtures">A level's fixture list.</param>
    public LampFixtureIndex(IReadOnlyList<LightFixture> fixtures)
    {
        ArgumentNullException.ThrowIfNull(fixtures);
        for (int i = 0; i < fixtures.Count; i++)
        {
            if (fixtures[i].SourceKey is { } key)
            {
                _byPlacement.TryAdd(key, i);
            }
        }
    }

    /// <summary>Finds the fixture attached to an exact mesh, even where lights overlap.</summary>
    /// <param name="placement">Authored level mesh.</param>
    /// <returns>The fixture's index or a negative value if it is not a lamp.</returns>
    public int FixtureFor(WorldPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(placement);
        return Find(LightFixture.KeyOf(placement));
    }

    /// <summary>Resolves a saved placement key against the current level's fixtures.</summary>
    /// <param name="sourceKey">Authored mesh name and transform.</param>
    /// <returns>The current index, or a negative value if the fitting is no longer present.</returns>
    public int Find(string sourceKey) => _byPlacement.GetValueOrDefault(sourceKey, -1);
}
