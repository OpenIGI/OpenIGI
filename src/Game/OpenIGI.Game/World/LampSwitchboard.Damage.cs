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
    /// <summary>Whether the fixture has lost its glass and can no longer be switched on.</summary>
    /// <param name="index">Fixture index.</param>
    /// <returns>True until the board is reset.</returns>
    public bool IsDestroyed(int index) => (uint)index < (uint)_lamps.Length && _lamps[index].Destroyed;

    /// <summary>Damages the first intact light along a clear bullet segment.</summary>
    /// <param name="preset">The active look.</param>
    /// <param name="start">Shot origin in metres.</param>
    /// <param name="end">Nearest obstruction or range limit in metres.</param>
    /// <param name="random">An effects stream independent of the mission simulation.</param>
    /// <param name="hit">Contact for the glass particles and sound.</param>
    /// <param name="terrain">Optional ground trace in engine units, checked only on a fixture hit.</param>
    /// <returns>Whether a fixture took damage.</returns>
    public bool TryShoot(GraphicsPreset preset, Vector3d start, Vector3d end, IgiRandom random, out LampHit hit,
        WorldRayCast? terrain = null)
    {
        ArgumentNullException.ThrowIfNull(random);
        hit = default;
        if (preset == GraphicsPreset.Vanilla || _lamps.Length == 0 || start == end)
        {
            return false;
        }

        double closest = (end - start).Length;
        Vector3d ray = (end - start) / closest;
        int index = -1;
        for (int i = 0; i < _lamps.Length; i++)
        {
            LightFixture fixture = _fixtures[i];
            Vector3d delta = fixture.Position - start;
            double distance = Vector3d.Dot(delta, ray);
            double radius = Math.Max(0.06, fixture.Extent);
            if (_lamps[i].Destroyed || distance < 0 || distance > closest + radius
                || delta.LengthSquared - (distance * distance) > (radius * radius) + 0.01)
            {
                continue;
            }

            Vector3d normal = fixture.IsDirectional ? fixture.Direction.ToVector3d().Normalized() : -ray;
            if (Vector3d.Dot(normal, ray) > 0)
            {
                normal = -normal;
            }

            Vector3d along = fixture.Axis.ToVector3d();
            if (along.LengthSquared < 0.5)
            {
                along = Vector3d.Cross(normal, Math.Abs(normal.Z) < 0.9 ? Vector3d.UnitZ : Vector3d.UnitX);
            }

            Vector3d across = Vector3d.Cross(normal, along).Normalized();
            along = Vector3d.Cross(across, normal);
            double length = fixture.HasRect ? fixture.HalfLength : radius;
            double width = fixture.HasRect ? fixture.HalfWidth : radius;

            // Intersect a thin glass cover, including grazing shots along long fluorescent tubes.
            // Unlike the wall switch this has no distance-dependent aiming tolerance.
            double enter = 0;
            double leave = closest;
            if (fixture.HasRect)
            {
                if (!Clip(along, length) || !Clip(across, width) || !Clip(normal, 0.045))
                {
                    continue;
                }
            }
            else
            {
                double square = (radius * radius) - (delta - (ray * distance)).LengthSquared;
                if (square < 0)
                {
                    continue;
                }

                enter = Math.Max(0, distance - Math.Sqrt(square));
                if (enter > closest)
                {
                    continue;
                }
            }

            closest = enter;
            index = i;
            hit = new(i, start + (ray * enter), normal, along, length, width, false);

            bool Clip(Vector3d axis, double extent)
            {
                double offset = Vector3d.Dot(delta, axis);
                double speed = Vector3d.Dot(ray, axis);
                if (Math.Abs(speed) < 1e-8)
                {
                    return Math.Abs(offset) <= extent;
                }

                double a = (offset - extent) / speed;
                double b = (offset + extent) / speed;
                enter = Math.Max(enter, Math.Min(a, b));
                leave = Math.Min(leave, Math.Max(a, b));
                return enter <= leave;
            }
        }

        if (index < 0 || (terrain is not null &&
            terrain(start * WorldScene.UnitsPerMetre, hit.Point * WorldScene.UnitsPerMetre, out _)))
        {
            hit = default;
            return false;
        }

        // The soda machine's advert has a backlight but no breakable diffuser.
        if (string.Equals(_fixtures[index].Texture, "214_01_1", StringComparison.OrdinalIgnoreCase))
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
