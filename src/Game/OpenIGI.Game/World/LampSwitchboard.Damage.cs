using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.World;

/// <summary>A bullet's contact with the glass of a light fixture, in metres.</summary>
/// <param name="Index">Index in the level fixture list.</param>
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

    /// <summary>Gets the fixture centre in metres when no animated placement is available.</summary>
    public Vector3d FixturePosition { get; init; }

    /// <summary>Shapes the glass fragments from the struck face and the authored fitting.</summary>
    /// <param name="index">Index in the level fixture list.</param>
    /// <param name="fixture">The struck fixture.</param>
    /// <param name="contact">The bullet contact in engine units.</param>
    /// <returns>Geometry for the impact, before the game applies damage.</returns>
    public static LampHit At(int index, in LightFixture fixture, WorldRayHit contact)
    {
        Vector3d normal = contact.Normal.ToVector3d().Normalized();
        Vector3d across = Vector3d.Cross(normal, fixture.Axis.ToVector3d());
        if (across.LengthSquared < 1e-8)
        {
            across = Vector3d.Cross(normal, Math.Abs(normal.Z) < 0.9 ? Vector3d.UnitZ : Vector3d.UnitX);
        }

        Vector3d along = Vector3d.Cross(across.Normalized(), normal);
        double radius = Math.Max(0.06, fixture.Extent);
        return new LampHit(index, contact.Position / WorldScene.UnitsPerMetre, normal, along,
            fixture.HasRect ? fixture.HalfLength : radius, fixture.HasRect ? fixture.HalfWidth : radius, false)
        {
            FixturePosition = fixture.Position,
        };
    }
}

/// <summary>Visible condition of a fitting damaged by the mission.</summary>
/// <param name="Index">Fixture index in the level survey.</param>
/// <param name="Destroyed">True for shattered glass, false for a flickering light.</param>
public readonly record struct LampCondition(int Index, bool Destroyed);

public sealed partial class LampSwitchboard
{
    private IReadOnlyList<LampCondition> _shownDamage = [];

    /// <summary>Whether the fixture has lost its glass and can no longer be switched on.</summary>
    /// <param name="index">Fixture index.</param>
    /// <returns>True until the board is reset.</returns>
    public bool IsDestroyed(int index) => (uint)index < (uint)_lamps.Length && _lamps[index].Destroyed;

    /// <summary>Reconciles persistent damage after loading, rewinding or receiving a multiplayer update.</summary>
    /// <param name="damage">The mission's current damaged fittings, replaced as a group when they change.</param>
    public void Synchronize(IReadOnlyList<LampCondition> damage)
    {
        ArgumentNullException.ThrowIfNull(damage);
        if (ReferenceEquals(_shownDamage, damage))
        {
            return;
        }

        foreach (LampCondition previous in _shownDamage)
        {
            if ((uint)previous.Index < (uint)_lamps.Length && !damage.Contains(previous))
            {
                RestoreSwitch(ref _lamps[previous.Index]);
                Revision++;
            }
        }

        foreach (LampCondition condition in damage)
        {
            ApplyCondition(condition);
        }

        _shownDamage = damage;
    }

    private void ApplyCondition(LampCondition hit)
    {
        int index = hit.Index;
        if ((uint)index >= (uint)_lamps.Length || _lamps[index].Destroyed)
        {
            return;
        }

        if (hit.Destroyed)
        {
            ref Lamp lamp = ref _lamps[index];
            lamp.Destroyed = true;
            lamp.Mode = LampMode.Off;
            lamp.WasBroken = false;
            lamp.Transition = LampTransition.Steady;
            lamp.Level = 0f;
            _events.RemoveAll(e => e.Index == index);
            Revision++;
        }
        else if (!IsFaulty(index))
        {
            Break(index);
        }
    }
}
