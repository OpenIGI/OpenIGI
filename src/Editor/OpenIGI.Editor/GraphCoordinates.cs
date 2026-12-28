using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.World;

namespace OpenIGI.Editor;

/// <summary>Converts between graph and world coordinates using the placement of this editor's live level.</summary>
internal sealed class GraphCoordinates
{
    private const string RelativeParameter = "Relative";

    /// <summary>
    /// Gets or sets where the running level drew a task, in world metres and its orientation: how a graph under an
    /// I.G.I. train finds its frame, since a train's "Position" is a distance along its rail and the car stands where its
    /// consist puts it (NavGraphs.Place reads the same placement).
    /// </summary>
    public Func<MissionTask, (Vector3d PositionMetres, Matrix3f Orientation)?>? PlacedFrame { get; set; }

    /// <summary>Gets where a graph's frame puts a node, in world metres.</summary>
    /// <param name="task">The AIGraph task.</param>
    /// <param name="local">The node's position as stored, in the graph's frame and world units.</param>
    /// <returns>The world position in metres.</returns>
    /// <remarks>
    /// The node plus the graph's position; under a placed model, that sum turned by the model's orientation and
    /// moved to its position, as the game places it.
    /// </remarks>
    public Vector3d ToWorldMetres(MissionTask task, Vector3d local)
    {
        (Vector3d offset, (Vector3d Position, Matrix3f Orientation)? frame) = Frame(task);
        Vector3d sum = offset + local;
        if (frame is { } parent)
        {
            sum = parent.Position + parent.Orientation.Transform(sum);
        }

        return sum / WorldUnits.PerMetre;
    }

    /// <summary>The inverse of <see cref="ToWorldMetres"/>.</summary>
    /// <param name="task">The AIGraph task.</param>
    /// <param name="worldMetres">A world position in metres.</param>
    /// <returns>The position in the graph's frame, in world units.</returns>
    public Vector3d ToLocalUnits(MissionTask task, Vector3d worldMetres)
    {
        (Vector3d offset, (Vector3d Position, Matrix3f Orientation)? frame) = Frame(task);
        Vector3d sum = worldMetres * WorldUnits.PerMetre;
        if (frame is { } parent)
        {
            sum = parent.Orientation.Transposed().Transform(sum - parent.Position);
        }

        return sum - offset;
    }

    /// <summary>Gets where a graph's own origin stands, in world metres: where its gizmo goes.</summary>
    /// <param name="task">The AIGraph task.</param>
    /// <returns>The position.</returns>
    public Vector3d OriginMetres(MissionTask task) => ToWorldMetres(task, Vector3d.Zero);

    /// <summary>Gets the "Graph position" that puts a graph's origin at a world point, through its parent's frame.</summary>
    /// <param name="task">The AIGraph task.</param>
    /// <param name="worldMetres">Where the origin should stand, in world metres.</param>
    /// <returns>The parameter's value, in world units.</returns>
    public Vector3d OffsetForOrigin(MissionTask task, Vector3d worldMetres) =>
        ToLocalUnits(task, worldMetres) + Frame(task).Offset;

    /// <summary>Gets the middle of a graph's nodes and the radius around it that holds them, in world metres.</summary>
    /// <param name="task">The AIGraph task.</param>
    /// <param name="graph">Its document.</param>
    /// <returns>The centre and radius, or <see langword="null"/> for a graph with no placed node.</returns>
    public (Vector3d Centre, double Radius)? BoundsMetres(MissionTask task, GraphDocument graph)
    {
        Vector3d min = new(double.MaxValue, double.MaxValue, double.MaxValue);
        Vector3d max = new(double.MinValue, double.MinValue, double.MinValue);
        bool any = false;
        foreach (GraphDocumentNode node in graph.Nodes)
        {
            if (node.PositionRecord < 0)
            {
                continue;
            }

            Vector3d p = ToWorldMetres(task, node.Position);
            min = new Vector3d(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
            max = new Vector3d(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
            any = true;
        }

        return any ? ((min + max) * 0.5, Math.Max(1.0, (max - min).Length * 0.5)) : null;
    }

    // A node stands at parent(offset + stored), in world units, where the two games differ in what offset and parent are.
    // I.G.I.: the offset is the graph's position, and a graph under a placed model is in the model's frame
    // (GraphFile.ApplyWorldOffset's second form). I.G.I. 2 (its graphs carry "Relative"): a relative graph rides its
    // parent and ignores its own position; any other graph is stored plus its position, in the world even under a parent
    // (Igi2AiGraphPlacement.Place puts the parent's frame on and takes it off again).
    private (Vector3d Offset, (Vector3d Position, Matrix3f Orientation)? Parent) Frame(MissionTask task)
    {
        Vector3d offset = TaskPresentation.PositionMetres(task) is { } metres ? metres * WorldUnits.PerMetre : Vector3d.Zero;
        (Vector3d, Matrix3f)? parent = task.Parent is { } owner
            && owner.FindParameter(WorldScene.ModelParameter) is not null
            && TaskPresentation.PositionMetres(owner) is { } at
            && TaskPresentation.Orientation(owner) is not null
                ? (at * WorldUnits.PerMetre, TaskPresentation.OrientationMatrix(owner))
                : task.Parent is { TypeName: "Train" } train && PlacedFrame?.Invoke(train) is { } car
                    ? (car.PositionMetres * WorldUnits.PerMetre, car.Orientation)
                    : null;
        if (task.FindParameter(RelativeParameter) is not { } relative)
        {
            return (offset, parent);
        }

        return relative.Arguments is [var flag] && ScriptValues.TryGetBool(flag, out bool isRelative) && isRelative
            ? (Vector3d.Zero, parent)
            : (offset, null);
    }
}
