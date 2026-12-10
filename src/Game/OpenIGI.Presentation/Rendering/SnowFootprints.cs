using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation.Rendering;

/// <summary>Where a print is pressed into the snow. Presentation only: what the eye sees, never what a guard hears.</summary>
public interface IFootprintSink
{
    /// <summary>A boot coming down.</summary>
    /// <param name="atMetres">Where the sole lands, in world metres.</param>
    /// <param name="heading">Which way the toe points, radians from +X.</param>
    void Boot(Vector3d atMetres, float heading);

    /// <summary>A body lying in the snow.</summary>
    /// <param name="atMetres">Where it lies, in world metres.</param>
    /// <param name="heading">Which way it lies along, radians from +X.</param>
    void Body(Vector3d atMetres, float heading);

    /// <summary>A wheel or a track rolled from one place to another.</summary>
    /// <param name="fromMetres">Where it was, in world metres.</param>
    /// <param name="toMetres">Where it is now.</param>
    /// <param name="halfWidth">Half the tyre's width, in metres.</param>
    void Roll(Vector3d fromMetres, Vector3d toMetres, float halfWidth);

    /// <summary>Legs dragged through the snow from one stride to the next.</summary>
    /// <param name="fromMetres">Where the walker was, in world metres, at their feet.</param>
    /// <param name="toMetres">Where they are now.</param>
    /// <remarks>Nothing by default: only snow deep enough to wade through keeps a trench.</remarks>
    void Wade(Vector3d fromMetres, Vector3d toMetres)
    {
    }
}

/// <summary>
/// Turns where everything stands into the prints it leaves: a boot every stride, left and right, for anyone on
/// their feet; the shape of a body for anyone lying dead; two ruts for a vehicle on the move.
/// </summary>
/// <remarks>
/// <para>
/// Read off positions rather than off the step events, deliberately. The step events belong to the simulation
/// of each title, and a print is presentation: taking it from the bodies as they are drawn needs nothing from
/// either game, works the same for a guard, a co-op partner whose steps were never simulated here, and the
/// player in either title, and cannot reach back into what a guard hears.
/// </para>
/// <para>
/// A walker who moves further than a few strides at once has been placed rather than walked — a respawn, a
/// cutscene cut, a ladder's top — and leaves no trail across the gap.
/// </para>
/// </remarks>
public sealed class SnowFootprints
{
    /// <summary>How far a walker goes between one boot and the next, in metres.</summary>
    public const float StrideMetres = 0.72f;

    /// <summary>How far either side of a walker's line the two feet fall.</summary>
    public const float StanceMetres = 0.11f;

    /// <summary>Half the gap between a vehicle's two ruts.</summary>
    public const float GaugeMetres = 0.8f;

    /// <summary>Half a rut's width.</summary>
    public const float RutHalfWidthMetres = 0.16f;

    // Further than this in one look and the walker was placed, not walked.
    private const double JumpMetres = 4.0;

    // A vehicle has to move this far before a rut is laid, so one standing still lays nothing.
    private const double RollMetres = 0.15;

    private readonly Dictionary<object, Track> _walkers = [];
    private readonly List<object> _gone = [];
    private int _generation;

    /// <summary>Gets how many walkers are being followed.</summary>
    public int Following => _walkers.Count;

    /// <summary>Starts a round of sightings; anyone not seen by <see cref="EndFrame"/> is forgotten.</summary>
    public void BeginFrame() => _generation++;

    /// <summary>Someone on their feet, or lying dead, at a place.</summary>
    /// <param name="key">Who: anything that stays the same object from frame to frame.</param>
    /// <param name="feetMetres">Where their feet are, in world metres.</param>
    /// <param name="dead">Whether they lie dead.</param>
    /// <param name="facing">Which way they face, radians from +X, for a body.</param>
    /// <param name="sink">Where the prints go.</param>
    public void Walker(object key, Vector3d feetMetres, bool dead, float facing, IFootprintSink sink)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(sink);

        if (!_walkers.TryGetValue(key, out Track walker))
        {
            _walkers[key] = new Track(feetMetres, false, _generation, 0f);
            if (dead)
            {
                sink.Body(feetMetres, facing);
            }

            return;
        }

        if (dead)
        {
            // Pressed again every frame, so the falling snow cannot fill a body's shape in under it.
            sink.Body(feetMetres, facing);
            _walkers[key] = walker with { Last = feetMetres, Generation = _generation };
            return;
        }

        double dx = feetMetres.X - walker.Last.X;
        double dy = feetMetres.Y - walker.Last.Y;
        double moved = Math.Sqrt((dx * dx) + (dy * dy));
        if (moved > JumpMetres)
        {
            _walkers[key] = new Track(feetMetres, walker.Left, _generation, walker.Heading);
            return;
        }

        if (moved < StrideMetres)
        {
            _walkers[key] = walker with { Generation = _generation };
            return;
        }

        float heading = MathF.Atan2((float)dy, (float)dx);
        float side = walker.Left ? 1f : -1f;
        Vector3d boot = new(
            feetMetres.X - (MathF.Sin(heading) * StanceMetres * side),
            feetMetres.Y + (MathF.Cos(heading) * StanceMetres * side),
            feetMetres.Z);
        sink.Boot(boot, heading);
        sink.Wade(walker.Last, feetMetres);
        _walkers[key] = new Track(feetMetres, !walker.Left, _generation, heading);
    }

    /// <summary>A vehicle at a place.</summary>
    /// <param name="key">Which vehicle.</param>
    /// <param name="centreMetres">Where its body's centre is over the ground, in world metres.</param>
    /// <param name="sink">Where the ruts go.</param>
    public void Vehicle(object key, Vector3d centreMetres, IFootprintSink sink)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(sink);

        if (!_walkers.TryGetValue(key, out Track last))
        {
            _walkers[key] = new Track(centreMetres, false, _generation, 0f);
            return;
        }

        double dx = centreMetres.X - last.Last.X;
        double dy = centreMetres.Y - last.Last.Y;
        double moved = Math.Sqrt((dx * dx) + (dy * dy));
        if (moved > JumpMetres * 4.0 || moved < RollMetres)
        {
            _walkers[key] = moved < RollMetres
                ? last with { Generation = _generation }
                : new Track(centreMetres, false, _generation, 0f);
            return;
        }

        float heading = MathF.Atan2((float)dy, (float)dx);
        double sideX = -MathF.Sin(heading) * GaugeMetres;
        double sideY = MathF.Cos(heading) * GaugeMetres;
        sink.Roll(
            new Vector3d(last.Last.X + sideX, last.Last.Y + sideY, last.Last.Z),
            new Vector3d(centreMetres.X + sideX, centreMetres.Y + sideY, centreMetres.Z),
            RutHalfWidthMetres);
        sink.Roll(
            new Vector3d(last.Last.X - sideX, last.Last.Y - sideY, last.Last.Z),
            new Vector3d(centreMetres.X - sideX, centreMetres.Y - sideY, centreMetres.Z),
            RutHalfWidthMetres);
        _walkers[key] = new Track(centreMetres, false, _generation, heading);
    }

    /// <summary>Forgets everyone not seen since <see cref="BeginFrame"/>.</summary>
    public void EndFrame()
    {
        _gone.Clear();
        foreach (KeyValuePair<object, Track> pair in _walkers)
        {
            if (pair.Value.Generation != _generation)
            {
                _gone.Add(pair.Key);
            }
        }

        foreach (object key in _gone)
        {
            _walkers.Remove(key);
        }
    }

    /// <summary>Forgets everyone, as changing level does.</summary>
    public void Clear() => _walkers.Clear();

    private readonly record struct Track(Vector3d Last, bool Left, int Generation, float Heading);
}
