using System.Collections.Immutable;
using OpenIGI.Core.Configuration.Presets;
using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.World;

/// <summary>A bullet's contact with the glass of a light fixture, in metres.</summary>
/// <param name="Index">Switchboard index.</param>
/// <param name="Point">Point on the glass.</param>
/// <param name="Normal">Face towards the shooter.</param>
/// <param name="Along">Long axis of the glass.</param>
/// <param name="HalfLength">Half the glass length.</param>
/// <param name="HalfWidth">Half the glass width.</param>
/// <param name="Destroyed">Whether the last of the glass gave way.</param>
public readonly record struct LampHit(int Index, Vector3d Point, Vector3d Normal, Vector3d Along,
    double HalfLength, double HalfWidth, bool Destroyed)
{
    /// <summary>Whether this is a lit panel that can flicker but never sheds glass.</summary>
    public bool FlickerOnly { get; init; }
}

public sealed partial class LampSwitchboard
{
    // The game thread publishes changes while background lighting casts can read the collision index.
    private volatile ImmutableHashSet<WorldPlacement> _removedFrames =
        ImmutableHashSet.Create<WorldPlacement>(ReferenceEqualityComparer.Instance);

    /// <summary>Whether the entire standalone fitting has shattered, including its frame.</summary>
    /// <param name="placement">The authored level placement.</param>
    /// <returns>False for embedded lights, which must keep their surrounding model.</returns>
    public bool IsFrameRemoved(WorldPlacement placement) => _removedFrames.Contains(placement);

    /// <summary>Whether the fixture has lost its glass and can no longer be switched on.</summary>
    /// <param name="index">Fixture index.</param>
    /// <returns>True until the board is reset.</returns>
    public bool IsDestroyed(int index) => (uint)index < (uint)_lamps.Length && _lamps[index].Destroyed;

    /// <summary>Applies an already resolved glass impact to the struck placement's own switch.</summary>
    /// <param name="preset">The active look.</param>
    /// <param name="placement">The placement the bullet entered.</param>
    /// <param name="contact">The bullet contact in engine units.</param>
    /// <param name="random">An effects stream independent of the mission simulation.</param>
    /// <param name="hit">Contact for the glass particles and sound.</param>
    /// <returns>Whether a fixture took damage.</returns>
    public bool TryShoot(GraphicsPreset preset, WorldPlacement placement, WorldRayHit contact, IgiRandom random, out LampHit hit)
    {
        ArgumentNullException.ThrowIfNull(random);
        hit = default;
        if (preset == GraphicsPreset.Vanilla || contact.IsExit || contact.OnTerrain)
        {
            return false;
        }

        int index = FixtureFor(placement);
        if (index < 0 || _lamps[index].Destroyed)
        {
            return false;
        }

        // The collision supplies the contact. The fixture dimensions only shape the shards.
        LightFixture fixture = _fixtures[index];
        Vector3d normal = contact.Normal.ToVector3d().Normalized();
        Vector3d across = Vector3d.Cross(normal, fixture.Axis.ToVector3d());
        if (across.LengthSquared < 1e-8)
        {
            across = Vector3d.Cross(normal, Math.Abs(normal.Z) < 0.9 ? Vector3d.UnitZ : Vector3d.UnitX);
        }

        Vector3d along = Vector3d.Cross(across.Normalized(), normal);
        double radius = Math.Max(0.06, fixture.Extent);
        hit = new(index, contact.Position / WorldScene.UnitsPerMetre, normal, along,
            fixture.HasRect ? fixture.HalfLength : radius, fixture.HasRect ? fixture.HalfWidth : radius, false);

        // The soda machine's advert has a backlight but no breakable diffuser.
        if (string.Equals(fixture.Texture, "214_01_1", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsFaulty(index))
            {
                Break(index);
            }

            hit = hit with { FlickerOnly = true };
            return true;
        }

        ref Lamp lamp = ref _lamps[index];
        if (lamp.HitsLeft == 0)
        {
            lamp.HitsLeft = 1 + (int)random.NextBounded(4);
        }

        if (--lamp.HitsLeft == 0)
        {
            if (LampDetector.IsNamedLightFixture(placement.Instance.Name))
            {
                _removedFrames = _removedFrames.Add(placement);
            }

            lamp.Destroyed = true;
            lamp.Mode = LampMode.Off;
            lamp.WasBroken = false;
            lamp.Transition = LampTransition.Steady;
            lamp.Level = 0f;
            _events.RemoveAll(e => e.Index == index);
            Revision++;
            hit = hit with { Destroyed = true };
        }
        else if (!IsFaulty(index))
        {
            Break(index);
        }

        return true;
    }
}
