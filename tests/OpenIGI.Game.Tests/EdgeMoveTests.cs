using OpenIGI.Core.Numerics;
using OpenIGI.Game.CloseCombat;
using OpenIGI.Game.CloseCombat.Edges;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Finding ledges and rails, and sending bodies over them.</summary>
public sealed class EdgeMoveTests
{
    private static readonly double Metre = WorldUnits.FromMetres(1.0);

    /// <summary>A floor that ends ahead in a drop is a ledge at its end; a floor that goes on, or ends in a step down, is none.</summary>
    [Fact]
    public void ALedgeIsFoundWhereTheFloorDrops()
    {
        Edge edge = Assert.NotNull(EdgeFinder.Find(Level(floorEndsAt: 1.0, dropMetres: 5.0, railHeight: null), Vector3d.Zero, 0f, 0.1, 1.6));
        Assert.Equal(EdgeKind.Ledge, edge.Kind);
        Assert.InRange(edge.Metres, 1.0, 1.1 + 1e-6);

        Assert.Null(EdgeFinder.Find(Level(floorEndsAt: 1.0, dropMetres: 1.0, railHeight: null), Vector3d.Zero, 0f, 0.1, 1.6));
        Assert.Null(EdgeFinder.Find(Level(floorEndsAt: 9.0, dropMetres: 5.0, railHeight: null), Vector3d.Zero, 0f, 0.1, 1.6));
    }

    /// <summary>A rail at the floor's end is found with its top; a wall there is no edge.</summary>
    [Fact]
    public void ARailOverADropIsFoundAndAWallIsNot()
    {
        Edge rail = Assert.NotNull(EdgeFinder.Find(Level(floorEndsAt: 1.0, dropMetres: 5.0, railHeight: 1.0), Vector3d.Zero, 0f, 0.1, 1.6));
        Assert.Equal(EdgeKind.Rail, rail.Kind);
        Assert.Equal(1.0, rail.Metres, 2);
        Assert.Equal(1.0, rail.TopMetres, 2);

        Assert.Null(EdgeFinder.Find(Level(floorEndsAt: 1.0, dropMetres: 5.0, railHeight: 2.0), Vector3d.Zero, 0f, 0.1, 1.6));
    }

    [Fact]
    public void OnlyDraggedBodyClipsRemainAndKeepTheirOriginalIds()
    {
        Assert.Equal([EdgeMoveKind.DumpOffLedge, EdgeMoveKind.DumpOverRail], EdgeMoves.All);
        Assert.Equal(946, EdgeMoves.ClipId(EdgeMoveKind.DumpOffLedge));
        Assert.Equal(947, EdgeMoves.ClipId(EdgeMoveKind.DumpOverRail));
    }

    /// <summary>A dumped body is carried up over the rail and out past it, then let go there to fall.</summary>
    [Fact]
    public void ADumpedBodyIsLetGoPastTheEdge()
    {
        Body body = new();
        BodyDrag drag = new();
        drag.Continue(body, BodyGrip.RightHand);
        Edge rail = new(EdgeKind.Rail, 1.0, 1.0);
        EdgeDump dump = new();
        Assert.True(dump.Begin(drag, rail, Vector3d.Zero, 0f));
        Assert.Equal(EdgeMoveKind.DumpOverRail, dump.Kind);

        double highest = double.MinValue;
        int ticks = 0;
        while (dump.Busy && ticks++ < 300)
        {
            dump.Tick(1f / 30f, drag, Vector3d.Zero, 0f);
            highest = Math.Max(highest, body.Anchor.Z);
        }

        Assert.True(body.Dropped);
        Assert.False(drag.Active);
        Assert.True(highest >= 1.0 * Metre);
        Assert.True(body.Anchor.Y > 1.0 * Metre);
        Assert.True(body.Anchor.Z < 0.0);
    }

    // A floor at nought from the feet back to a line ahead, a drop below it beyond, and maybe a rail on the line.
    private static WorldRayCast Level(double floorEndsAt, double dropMetres, double? railHeight) =>
        (Vector3d origin, Vector3d end, out WorldRayHit hit) =>
        {
            hit = default;
            double edge = floorEndsAt * Metre;
            if (railHeight is { } height && (origin.Y - edge) * (end.Y - edge) <= 0.0 && origin.Y != end.Y)
            {
                double t = (edge - origin.Y) / (end.Y - origin.Y);
                double z = origin.Z + ((end.Z - origin.Z) * t);
                if (z >= 0.0 && z <= height * Metre)
                {
                    Vector3d at = origin + ((end - origin) * t);
                    hit = new WorldRayHit(at, new Vector3f(0f, -1f, 0f), (at - origin).Length);
                    return true;
                }
            }

            double floor = origin.Y <= edge ? 0.0 : -dropMetres * Metre;
            if (origin.Z >= floor && end.Z <= floor && origin.X == end.X && origin.Y == end.Y)
            {
                Vector3d at = new(origin.X, origin.Y, floor);
                hit = new WorldRayHit(at, new Vector3f(0f, 0f, 1f), origin.Z - floor);
                return true;
            }

            return false;
        };

    private sealed class Body : IDraggableBody
    {
        public int Id => 2;

        public Vector3d Hips => new(0.0, 0.8 * Metre, 0.1 * Metre);

        public Vector3d GripPoint(BodyGrip grip) =>
            grip is BodyGrip.LeftFoot or BodyGrip.RightFoot ? new(0.0, 1.9 * Metre, 0.1 * Metre) : new(0.0, 0.3 * Metre, 0.1 * Metre);

        public bool CanBeDragged => !Dropped;

        public Vector3d Anchor { get; private set; }

        public bool Dropped { get; private set; }

        public void Grab(BodyGrip grip)
        {
        }

        public void Pull(Vector3d anchor) => Anchor = anchor;

        public void Drop() => Dropped = true;
    }
}
