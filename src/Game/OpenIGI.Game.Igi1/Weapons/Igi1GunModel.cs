using OpenIGI.Core.Numerics;
using OpenIGI.Formats.World;
using OpenIGI.Game.Physics;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Weapons;

/// <summary>One part of a gun in its attachment tree, in engine units.</summary>
/// <remarks>
/// ATTA offsets follow the parent's raw draw frame. Vertices use the task frame, composed from each
/// transposed attachment basis. The distinction matters for the second Uzi and its attached flash.
/// </remarks>
/// <param name="Position">The part's origin relative to the root.</param>
/// <param name="Draw">The accumulated draw frame.</param>
/// <param name="Task">The accumulated task frame.</param>
public readonly record struct GunPartFrame(Vector3f Position, Matrix3f Draw, Matrix3f Task)
{
    /// <summary>Gets the frame of the root of a gun or of a part attached directly to a bone.</summary>
    public static GunPartFrame Root { get; } = new(Vector3f.Zero, Matrix3f.Identity, Matrix3f.Identity);

    /// <summary>Composes this frame with one attachment.</summary>
    /// <param name="child">The attached part.</param>
    /// <returns>The child's frame in the same root space.</returns>
    public GunPartFrame Descend(WorldObject child)
    {
        ArgumentNullException.ThrowIfNull(child);
        return new(
            Position + Draw.Transposed().Transform(child.Position),
            Draw * child.Orientation,
            Task * child.Orientation.Transposed());
    }
}

/// <summary>Resolves the parts of a Project I.G.I. weapon from the mission's model packs.</summary>
public static class Igi1GunModel
{
    /// <summary>The transient muzzle flash, which never contributes to a dropped weapon's shape.</summary>
    public const string GunFlameTaskType = "TASKTYPE_GUNFLAME";

    /// <summary>Looks up the task that owns an attached part.</summary>
    /// <param name="magic">The mission's attachment definitions.</param>
    /// <param name="modelName">The model of the part.</param>
    /// <returns>The task type name, or an empty string for an unclassified part.</returns>
    public static string TaskTypeOf(MagicObjectRegistry magic, string modelName)
    {
        ArgumentNullException.ThrowIfNull(magic);
        return magic.TryGet(modelName, out MagicObjectDefinition definition)
            ? magic.TaskTypeName(definition.TaskType)
            : string.Empty;
    }

    /// <summary>Builds a dropped gun's shape directly from the highest-detail MEF vertices.</summary>
    /// <param name="models">The mission's model resolver.</param>
    /// <param name="magic">The mission's attachment definitions.</param>
    /// <param name="modelName">The weapon's root model.</param>
    /// <returns>The rigid parts in gun-local space, or <see langword="null"/> for a missing or empty model.</returns>
    public static DroppedGunCollider? CreateCollider(ModelResolver models, MagicObjectRegistry magic, string modelName)
    {
        if (!WorldObject.TryBuild(modelName, models, magic, out WorldObject? root) || root is null)
        {
            return null;
        }

        List<Vector3f> vertices = [];
        Add(root, GunPartFrame.Root);
        return vertices.Count == 0 ? null : new DroppedGunCollider(vertices);

        void Add(WorldObject node, GunPartFrame frame)
        {
            MefModel model = node.Models.Highest;
            if (!model.IsEmpty && model.DrawRecords.Count > 0 && TaskTypeOf(magic, node.Name) != GunFlameTaskType)
            {
                Matrix3f basis = frame.Task.Transposed();
                foreach (MefVertex vertex in model.Vertices)
                {
                    vertices.Add(frame.Position + basis.Transform(vertex.Position));
                }
            }

            foreach (WorldObject child in node.Children)
            {
                Add(child, frame.Descend(child));
            }
        }
    }
}
