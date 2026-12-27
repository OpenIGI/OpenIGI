using System.Runtime.InteropServices;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;

namespace OpenIGI.Presentation.Igi1.World;

/// <summary>Projected static surfaces in world metres, indexed once per scene for grass scattering.</summary>
internal sealed class GrassFloorMask
{
    private const double CellSize = 4;
    // Allow for the spread of the roots and blades leaning across the edge of a slab.
    private const double Margin = 0.35;
    private readonly Dictionary<(int X, int Y), List<int>> _cells = [];
    private readonly List<Face> _faces = [];
    private readonly List<Face> _oversized = [];

    internal static GrassFloorMask Build(WorldScene scene)
    {
        GrassFloorMask mask = new();
        Vector3d[] points = [];
        foreach (var placement in scene.Placements)
        {
            // Use the visible mesh, including interior floors missing from the collision hull.
            // Static structures can also be placed as ordinary rigid objects.
            var owner = placement.Owner;
            if (!owner.HasTree || !owner.HasType)
            {
                continue;
            }

            // Both are declared by level data. Match the task types registered for this mission.
            var types = owner.Tree.Types;
            types.TryGet(Igi1SectorVisibility.SectorObjectType, out var building);
            types.TryGet("EditRigidObj", out var rigid);
            if ((owner.Type != building && owner.Type != rigid)
                || !ShelterHeightField.IsStaticShelter(placement))
            {
                continue;
            }

            var vertices = placement.Model.Vertices;
            if (points.Length < vertices.Length)
            {
                points = new Vector3d[vertices.Length];
            }

            var rotation = placement.Orientation.Transposed();
            for (int i = 0; i < vertices.Length; ++i)
            {
                points[i] = placement.Position + WorldScene.ToMetres(rotation.Transform(vertices[i].Position).ToVector3d());
            }

            foreach (var (a, b, c) in placement.Model.Triangles())
            {
                mask.Add(points[a], points[b], points[c]);
            }
        }

        return mask;
    }

    private static int Cell(double coordinate) =>
        (int)Math.Clamp(Math.Floor(coordinate / CellSize), int.MinValue, int.MaxValue - 1);

    internal void Add(Vector3d a, Vector3d b, Vector3d c)
    {
        var normal = Vector3d.Cross(b - a, c - a);
        // Keep ramps and both windings of a floor. Ignore walls and degenerate faces.
        if (!double.IsFinite(normal.LengthSquared) || Math.Abs(normal.Z) < 1e-8
            || normal.Z * normal.Z < 0.36 * normal.LengthSquared)
        {
            return;
        }

        int left = Cell(Math.Min(a.X, Math.Min(b.X, c.X)) - Margin);
        int right = Cell(Math.Max(a.X, Math.Max(b.X, c.X)) + Margin);
        int bottom = Cell(Math.Min(a.Y, Math.Min(b.Y, c.Y)) - Margin);
        int top = Cell(Math.Max(a.Y, Math.Max(b.Y, c.Y)) + Margin);
        var face = new Face(a, b, c, normal / normal.Z);
        // Bound memory use for custom meshes spanning a whole map.
        if ((right - (double)left + 1) * (top - (double)bottom + 1) > 4096)
        {
            _oversized.Add(face);
            return;
        }

        int index = _faces.Count;
        _faces.Add(face);
        for (int y = bottom; y <= top; ++y)
        {
            for (int x = left; x <= right; ++x)
            {
                if (!_cells.TryGetValue((x, y), out var indices))
                {
                    _cells.Add((x, y), indices = []);
                }

                indices.Add(index);
            }
        }
    }

    internal bool Covers(Vector3d point, double reach = 1)
    {
        foreach (ref readonly var face in CollectionsMarshal.AsSpan(_oversized))
        {
            if (face.Covers(point, reach))
            {
                return true;
            }
        }

        if (!_cells.TryGetValue((Cell(point.X), Cell(point.Y)), out var indices))
        {
            return false;
        }

        var faces = CollectionsMarshal.AsSpan(_faces);
        foreach (int index in indices)
        {
            if (faces[index].Covers(point, reach))
            {
                return true;
            }
        }

        return false;
    }

    private readonly record struct Face(Vector3d A, Vector3d B, Vector3d C, Vector3d Plane)
    {
        public bool Covers(Vector3d point, double reach)
        {
            // Interpolate at the root, so a balcony, an eave or a bridge above it leaves the ground open.
            double height = Vector3d.Dot(A - point, Plane);
            if (height < -0.5 || height > reach)
            {
                return false;
            }

            double ab = Side(A, B, point), bc = Side(B, C, point), ca = Side(C, A, point);
            return (ab >= 0 && bc >= 0 && ca >= 0) || (ab <= 0 && bc <= 0 && ca <= 0)
                || NearEdge(A, B, point) || NearEdge(B, C, point) || NearEdge(C, A, point);
        }

        private static double Side(Vector3d a, Vector3d b, Vector3d p) =>
            ((b.X - a.X) * (p.Y - a.Y)) - ((b.Y - a.Y) * (p.X - a.X));

        private static bool NearEdge(Vector3d a, Vector3d b, Vector3d p)
        {
            double x = p.X - a.X, y = p.Y - a.Y, dx = b.X - a.X, dy = b.Y - a.Y;
            double t = Math.Clamp(((x * dx) + (y * dy)) / ((dx * dx) + (dy * dy)), 0, 1);
            x -= dx * t;
            y -= dy * t;
            return (x * x) + (y * y) <= Margin * Margin;
        }
    }
}
