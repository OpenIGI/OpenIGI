using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat.Animation;
using OpenIGI.Game.World;

namespace OpenIGI.Game.CloseCombat.Edges;

/// <summary>A move that sends a body over an edge.</summary>
public enum EdgeMoveKind
{
    /// <summary>A dragged body rolled off a ledge.</summary>
    DumpOffLedge,

    /// <summary>A dragged body heaved over a rail.</summary>
    DumpOverRail,
}

/// <summary>The edge moves' takes, lengths and reaches.</summary>
public static class EdgeMoves
{
    /// <summary>The first clip id the mover's side of an edge move is built under, one a move in <see cref="EdgeMoveKind"/> order.</summary>
    public const int FirstClipId = 946;

    /// <summary>Gets every move, in order.</summary>
    public static IReadOnlyList<EdgeMoveKind> All { get; } = Enum.GetValues<EdgeMoveKind>();

    /// <summary>Gets the take a move plays.</summary>
    /// <param name="kind">The move.</param>
    /// <returns>The take's name.</returns>
    public static string Take(EdgeMoveKind kind) => kind switch
    {
        EdgeMoveKind.DumpOffLedge => "dump_ledge",
        _ => "dump_rail",
    };

    /// <summary>Gets how long a move's take runs, in seconds: the player's own motion's length, or the measured one.</summary>
    /// <param name="kind">The move.</param>
    /// <returns>The length.</returns>
    public static float Seconds(EdgeMoveKind kind) =>
        MotionLibrary.Current is { } motion && motion.TryGet(Take(kind), out MotionTake? take) ? take.Duration : kind switch
        {
            EdgeMoveKind.DumpOffLedge => 1.52f,
            _ => 3.8f,
        };

    /// <summary>Gets the clip id the mover's side of a move is built under.</summary>
    /// <param name="kind">The move.</param>
    /// <returns>The id.</returns>
    public static int ClipId(EdgeMoveKind kind) => FirstClipId + (int)kind;

    /// <summary>Finds an edge a dragged body could be sent over: ahead of the dragger, beyond the body.</summary>
    /// <param name="cast">The level's surfaces.</param>
    /// <param name="dragger">Where the dragger's feet stand, in world units.</param>
    /// <param name="facing">Which way the dragger faces, in radians.</param>
    /// <returns>The edge, or <see langword="null"/>.</returns>
    public static Edge? DumpEdge(WorldRayCast cast, Vector3d dragger, float facing) => EdgeFinder.Find(cast, dragger, facing, 0.4, 1.6);
}

/// <summary>The moments a step of an edge move passed.</summary>
[Flags]
public enum EdgeMoments
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>The body went over: it is let go to fall.</summary>
    Over = 1 << 0,

    /// <summary>The move is over and the mover has their control back.</summary>
    Finished = 1 << 1,
}

/// <summary>A dragged body sent over an edge: carried up to it and out past it by the dragger's hands, then let go to fall.</summary>
public sealed class EdgeDump
{
    // Where, in the dragger's frame and in metres, the hands carry the body: from where they held it, to the edge's top, then
    // out past it and down.
    private const double OutMetres = 0.8;
    private const double DownMetres = 1.0;
    private const float AtEdgeFraction = 0.5f;

    private Vector3f _from;
    private Edge _edge;

    /// <summary>Gets the dump under way.</summary>
    public EdgeMoveKind Kind { get; private set; }

    /// <summary>Gets how far through the take, 0 to 1.</summary>
    public float Progress { get; private set; }

    /// <summary>Gets whether a dump is under way.</summary>
    public bool Busy { get; private set; }

    /// <summary>Starts sending the body a drag holds over an edge.</summary>
    /// <param name="drag">The drag.</param>
    /// <param name="edge">The edge, ahead of the dragger.</param>
    /// <param name="dragger">Where the dragger's feet are, in world units.</param>
    /// <param name="facing">Which way the dragger faces, in radians.</param>
    /// <returns>Whether it began: only with a body in hand.</returns>
    public bool Begin(BodyDrag drag, Edge edge, Vector3d dragger, float facing)
    {
        ArgumentNullException.ThrowIfNull(drag);
        if (Busy || drag.Body is null || drag.PuttingDown)
        {
            return false;
        }

        Vector3d from = BodyDrag.Anchor(dragger, facing) - dragger;
        _from = CloseCombatFrame.ToLocal(facing, new Vector3f((float)from.X, (float)from.Y, (float)from.Z));
        _edge = edge;
        Kind = edge.Kind == EdgeKind.Ledge ? EdgeMoveKind.DumpOffLedge : EdgeMoveKind.DumpOverRail;
        Progress = 0f;
        Busy = true;
        return true;
    }

    /// <summary>Runs the dump one step.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <param name="drag">The drag.</param>
    /// <param name="dragger">Where the dragger's feet are, in world units.</param>
    /// <param name="facing">Which way the dragger faces, in radians.</param>
    /// <returns>The moments the step passed.</returns>
    public EdgeMoments Tick(float seconds, BodyDrag drag, Vector3d dragger, float facing)
    {
        ArgumentNullException.ThrowIfNull(drag);
        if (!Busy)
        {
            return EdgeMoments.None;
        }

        if (drag.Body is not { } body)
        {
            Busy = false;
            return EdgeMoments.Finished;
        }

        Progress = Math.Min(1f, Progress + (Math.Max(seconds, 0f) / EdgeMoves.Seconds(Kind)));
        body.Pull(dragger + CarriedAt(facing, Progress));
        if (Progress < 1f)
        {
            return EdgeMoments.None;
        }

        drag.DropNow();
        Busy = false;
        return EdgeMoments.Over | EdgeMoments.Finished;
    }

    /// <summary>Breaks off the dump: the body stays in hand where it is.</summary>
    public void BreakOff()
    {
        Busy = false;
        Progress = 0f;
    }

    // Where the hands carry the body at a moment, from the dragger's feet, in world units.
    private Vector3d CarriedAt(float facing, float progress)
    {
        float metre = (float)WorldUnits.FromMetres(1.0);
        Vector3f top = new(0f, (float)_edge.Metres * metre, (float)(_edge.TopMetres + 0.2) * metre);
        Vector3f past = new(0f, (float)(_edge.Metres + OutMetres) * metre, (float)-DownMetres * metre);
        Vector3f local = progress < AtEdgeFraction
            ? Vector3f.Lerp(_from, top, progress / AtEdgeFraction)
            : Vector3f.Lerp(top, past, (progress - AtEdgeFraction) / (1f - AtEdgeFraction));
        Vector3f world = CloseCombatFrame.ToWorld(facing, local);
        return new Vector3d(world.X, world.Y, world.Z);
    }
}
