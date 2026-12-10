using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation.Rendering;

/// <summary>One flake of the blizzard, in world metres.</summary>
/// <remarks>
/// A flake keeps its slot for as long as the blizzard runs, and its slot is where its vertices are: the
/// meshes are animated, so each vertex's previous position is the one this flake had last frame, and the
/// temporal resolve reads every flake's own motion from that. Nothing may move a flake to another slot.
/// </remarks>
internal struct BlizzardFlake
{
    public Vector3d Position;

    /// <summary>Where it was at the previous tick, which the frame draws it between.</summary>
    public Vector3d Previous;

    public Vector3f Velocity;

    /// <summary>How fast it settles in still air, in metres per second.</summary>
    public float Terminal;

    /// <summary>How quickly it takes up the air's velocity, per second.</summary>
    public float Drag;

    /// <summary>A number of its own, nought to one, for everything about it that is fixed for life.</summary>
    public float Seed;

    /// <summary>Its size, as a share of its volume's flake diameter.</summary>
    public float Scale;

    /// <summary>The axis it tumbles about, unit length.</summary>
    public Vector3f SpinAxis;

    /// <summary>How far it has turned about that axis, in radians, and how fast it turns.</summary>
    public float Spin;
    public float SpinRate;

    /// <summary>Which shape on the sheet a sprite flake is drawn with.</summary>
    public int Cell;

    /// <summary>Whether it is out of sight this tick: under a roof, or below the ground.</summary>
    public bool Hidden;

    /// <summary>
    /// How many more frames it is drawn collapsed to a point, after being put somewhere it did not fly to:
    /// its vertices last frame were somewhere else entirely, and drawn whole it would be read as having
    /// streaked across the view.
    /// </summary>
    public byte Collapsed;
}

/// <summary>One sheet of blown snow streaming past with the gale.</summary>
internal struct BlizzardDrift
{
    public Vector3d Position;
    public Vector3d Previous;
    public float Size;
    public float Age;
    public float Life;
    public float Seed;

    /// <summary>How much of the wind's speed it travels at.</summary>
    public float Carry;
}
