using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi2.Collision;

/// <summary>
/// The I.G.I. 2 solids of another game's placed models, kept where that game has them: a train, a helicopter, a lift or a door
/// that moves carries its solid along, and what rides it.
/// </summary>
/// <remarks>
/// <para>
/// The host moves its placed models' collision as they move (Project I.G.I.'s <see cref="ObjectCollisionIndex"/>);
/// <see cref="Follow"/> copies each placement's pose as it stands onto its solid, once a tick, so I.G.I. 2's rounds, sight and
/// feet meet the model where it is.
/// </para>
/// <para>
/// A model that carries a graph is the graph's parent (<see cref="IAttachParent"/>): its nodes are held in the model's frame and
/// ride its solid, as a graph under one of I.G.I. 2's own movers rides it (<c>0x4F9770</c> holds a node so in Project I.G.I.).
/// </para>
/// </remarks>
public sealed class Igi2PlacedCarriers
{
    private readonly IReadOnlyDictionary<WorldPlacement, Igi2RigidObject> _solids;
    private readonly Func<WorldPlacement, (bool Found, Vector3d PositionMetres, Matrix3f Orientation)>? _pose;
    private readonly Func<WorldPlacement, bool>? _isOut;
    private readonly float[] _orientation = new float[9];

    /// <summary>Initializes a new instance of the <see cref="Igi2PlacedCarriers"/> class.</summary>
    /// <param name="solids">Each placement's solid, as <see cref="Igi2PlacedCollision.Build"/> made them.</param>
    /// <param name="pose">Where a placement's collision stands now, or <see langword="null"/> for a level whose models stay put.</param>
    public Igi2PlacedCarriers(
        IReadOnlyDictionary<WorldPlacement, Igi2RigidObject> solids,
        Func<WorldPlacement, (bool Found, Vector3d PositionMetres, Matrix3f Orientation)>? pose = null)
    {
        _solids = solids ?? throw new ArgumentNullException(nameof(solids));
        _pose = pose;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Igi2PlacedCarriers"/> class that keeps each solid as the host's collision has
    /// its placement: where it stands, and whether it is in the level at all (<see cref="ObjectCollisionIndex.IsOutOfWorld"/>).
    /// </summary>
    /// <param name="solids">Each placement's solid, as <see cref="Igi2PlacedCollision.Build"/> made them.</param>
    /// <param name="host">The host's collision of the same placements.</param>
    /// <remarks>
    /// <para>
    /// The host opens a lift's doors inside its model and leaves a gate's leaf where it hangs, letting bodies through by the open
    /// state alone; it hides a cutscene's props and a destroyed object's whole model the same way. Followed by pose alone, each
    /// stood in I.G.I. 2's lines where it was, an invisible wall.
    /// </para>
    /// <para>
    /// A placement the host leaves out of its human trace (<see cref="ObjectCollisionIndex.IsLeftOutOfHumanTrace"/>) loses the
    /// mesh level I.G.I. 2's humans move by, the one the host's human trace reads: a lift shaft's volumes still stop rounds and
    /// sight, and no longer the player boarding the car.
    /// </para>
    /// </remarks>
    public Igi2PlacedCarriers(IReadOnlyDictionary<WorldPlacement, Igi2RigidObject> solids, ObjectCollisionIndex host)
        : this(solids, PoseOf(host ?? throw new ArgumentNullException(nameof(host))))
    {
        _isOut = host.IsOutOfWorld;
        foreach ((WorldPlacement placement, Igi2RigidObject solid) in solids)
        {
            if (solid.Mesh(Humans.Igi2Human.FootingMesh) is not null && host.IsLeftOutOfHumanTrace(placement))
            {
                Igi2CollisionMesh?[] meshes = [.. solid.Meshes];
                meshes[Humans.Igi2Human.FootingMesh] = null;
                solid.ChangeModel(meshes, solid.Radius);
            }
        }
    }

    private static Func<WorldPlacement, (bool Found, Vector3d PositionMetres, Matrix3f Orientation)> PoseOf(ObjectCollisionIndex host) =>
        placement => (host.TryGetPose(placement, out Vector3d at, out Matrix3f turn), at, turn);

    /// <summary>Gets a model's solid as a parent its riders are held relative to, or <see langword="null"/> when it has none.</summary>
    /// <param name="model">The model's task.</param>
    /// <returns>The parent.</returns>
    public IAttachParent? Carrier(GameTask model)
    {
        ArgumentNullException.ThrowIfNull(model);
        foreach ((WorldPlacement placement, Igi2RigidObject solid) in _solids)
        {
            if (ReferenceEquals(placement.Owner, model) && !placement.IsAttached)
            {
                return solid;
            }
        }

        return null;
    }

    /// <summary>Moves each solid to where the host has its placement now, and takes it out of the level while the host has it out.</summary>
    public void Follow()
    {
        if (_pose is null)
        {
            return;
        }

        foreach ((WorldPlacement placement, Igi2RigidObject solid) in _solids)
        {
            if (_isOut is not null)
            {
                solid.IsInWorld = !_isOut(placement);
            }

            (bool found, Vector3d metres, Matrix3f orientation) = _pose(placement);
            if (!found)
            {
                continue;
            }

            solid.Position = metres * WorldScene.UnitsPerMetre;
            orientation.CopyTo(_orientation);
            _orientation.CopyTo(solid.Orientation, 0);
        }
    }

}
