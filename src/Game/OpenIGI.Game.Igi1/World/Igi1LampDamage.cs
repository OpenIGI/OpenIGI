using System.Collections.Immutable;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Replays;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.World;

/// <summary>Owns glass durability, the removed meshes and their independent random stream for one level.</summary>
public sealed partial class Igi1LampDamage : ILevelReset
{
    private const int Shattered = -1;
    private readonly IReadOnlyList<LightFixture> _fixtures;
    private readonly LampFixtureIndex _index;
    private readonly Dictionary<int, WorldPlacement> _frames = [];
    private readonly Dictionary<int, int> _placementByFixture = [];
    private readonly Dictionary<int, int> _fixtureByPlacement = [];
    private readonly int[] _remaining;
    private readonly IgiRandom _random;
    private readonly (uint A, uint B, uint C) _seed;

    // The game thread publishes changes while background lighting casts can read the collision index.
    private volatile ImmutableHashSet<WorldPlacement> _removedFrames =
        ImmutableHashSet.Create<WorldPlacement>(ReferenceEqualityComparer.Instance);

    /// <summary>Starts a mission with each fitting intact.</summary>
    /// <param name="fixtures">The same ordered fixtures used by the optional switchboard.</param>
    /// <param name="missionId">Level number used to seed glass durability independently of weapon spread.</param>
    /// <param name="placements">Level meshes used when restoring a saved or replicated shattered frame.</param>
    public Igi1LampDamage(IReadOnlyList<LightFixture> fixtures, int missionId, IReadOnlyList<WorldPlacement> placements)
        : this(fixtures, new IgiRandom(0x4C414D50u ^ (uint)missionId))
    {
        ArgumentNullException.ThrowIfNull(placements);
        for (int i = 0; i < placements.Count; i++)
        {
            WorldPlacement placement = placements[i];
            if (_index.FixtureFor(placement) is >= 0 and var index)
            {
                _placementByFixture.TryAdd(index, i);
                _fixtureByPlacement.Add(i, index);
                if (LampDetector.IsNamedLightFixture(placement.Instance.Name))
                {
                    _frames.TryAdd(index, placement);
                }
            }
        }
    }

    internal Igi1LampDamage(IReadOnlyList<LightFixture> fixtures, IgiRandom random)
    {
        _index = new LampFixtureIndex(fixtures);
        _fixtures = fixtures;
        _remaining = new int[fixtures.Count];
        _random = random;
        _seed = random.State;
    }

    /// <summary>Gets an immutable view for lighting, including a loaded save or mirrored level.</summary>
    public IReadOnlyList<LampCondition> Conditions { get; private set; } = [];

    internal void Fold(ref SimulationHash hash)
    {
        // Keep checksums of runs without broken glass compatible with the original replay format.
        if (Conditions.Count == 0)
        {
            return;
        }

        hash.Add(_random);
        hash.Add(Conditions.Count);
        foreach (LampCondition lamp in Conditions)
        {
            hash.Add(lamp.Index);
            hash.Add(_remaining[lamp.Index]);
        }
    }

    /// <summary>Whether the entire standalone fitting has shattered, including its frame.</summary>
    /// <param name="placement">The authored level placement.</param>
    /// <returns>False for embedded lights, which must keep their surrounding model.</returns>
    public bool IsFrameRemoved(WorldPlacement placement) => _removedFrames.Contains(placement);

    /// <summary>Resolves a bullet entering the glass of a fitting.</summary>
    /// <param name="placement">The exact mesh struck by the round.</param>
    /// <param name="contact">The entry contact in engine units.</param>
    /// <param name="hit">The outcome for optional light, sound and particle effects.</param>
    /// <returns>Whether a fixture took damage.</returns>
    public bool TryShoot(WorldPlacement placement, WorldRayHit contact, out LampHit hit)
    {
        hit = default;
        if (!Igi1GameplayCVars.LampDamage.Value || contact.IsExit || contact.OnTerrain)
        {
            return false;
        }

        int index = _index.FixtureFor(placement);
        if (index < 0 || _remaining[index] < 0)
        {
            return false;
        }

        LightFixture fixture = _fixtures[index];
        hit = LampHit.At(index, fixture, contact);
        // The soda machine's advert has a backlight but no breakable diffuser.
        if (string.Equals(fixture.Texture, "214_01_1", StringComparison.OrdinalIgnoreCase))
        {
            if (_remaining[index] == 0)
            {
                _remaining[index] = 1;
                Publish();
            }

            hit = hit with { FlickerOnly = true };
            return true;
        }

        ref int remaining = ref _remaining[index];
        bool first = remaining == 0;
        if (first)
        {
            remaining = 1 + (int)_random.NextBounded(4);
        }

        if (--remaining == 0)
        {
            remaining = Shattered;
            if (LampDetector.IsNamedLightFixture(placement.Instance.Name))
            {
                _frames[index] = placement;
                _removedFrames = _removedFrames.Add(placement);
            }

            hit = hit with { Destroyed = true };
        }

        if (first || hit.Destroyed)
        {
            Publish();
        }

        return true;
    }

    private void Publish()
    {
        List<LampCondition> damaged = [];
        for (int i = 0; i < _remaining.Length; i++)
        {
            if (_remaining[i] != 0)
            {
                damaged.Add(new LampCondition(i, _remaining[i] == Shattered));
            }
        }

        Conditions = [.. damaged];
    }

    private void Restore((uint A, uint B, uint C) random, List<(int Index, int Remaining)> changes)
    {
        _random.Seed(random.A, random.B, random.C);
        if (changes.Count == Conditions.Count && changes.All(entry => _remaining[entry.Index] == entry.Remaining))
        {
            return;
        }

        Array.Clear(_remaining);
        var removed = _removedFrames.Clear();
        foreach ((int index, int remaining) in changes)
        {
            _remaining[index] = remaining;
            if (remaining == Shattered && _frames.TryGetValue(index, out WorldPlacement? placement))
            {
                removed = removed.Add(placement);
            }
        }

        _removedFrames = removed;
        _removedAt.Clear();
        TraceTick = null;
        Publish();
    }

    /// <inheritdoc/>
    public void MarkLevelStart()
    {
        // Every level starts with intact glass and the original seed.
    }

    /// <inheritdoc/>
    public void ResetToLevelStart(ObjectCollisionIndex? solids)
    {
        _removedFrames = _removedFrames.Clear();
        _removedAt.Clear();
        TraceTick = null;
        Conditions = [];
        Array.Clear(_remaining);
        _random.Seed(_seed.A, _seed.B, _seed.C);
    }
}
