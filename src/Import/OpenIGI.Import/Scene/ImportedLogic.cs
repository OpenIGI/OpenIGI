using OpenIGI.Core.Numerics;

namespace OpenIGI.Import.Scene;

/// <summary>What one of a map's working parts is, which says the task it becomes.</summary>
public enum LogicKind
{
    /// <summary>A volume that fires when bodies come into it.</summary>
    Trigger,

    /// <summary>A volume that hurts the bodies in it.</summary>
    Hurt,

    /// <summary>A volume that pushes the bodies in it.</summary>
    Push,

    /// <summary>Something a body presses.</summary>
    Button,

    /// <summary>Passes what it is told on, each output after its own delay.</summary>
    Relay,

    /// <summary>Fires again and again at an interval.</summary>
    Timer,

    /// <summary>A model that slides, swings, spins or follows a path.</summary>
    Mover,

    /// <summary>A model that breaks when hurt enough.</summary>
    Breakable,

    /// <summary>A climb line.</summary>
    Ladder,

    /// <summary>A point of a mover's path.</summary>
    PathPoint,

    /// <summary>The sky the map is open to, which lights it with its sun though it brings no ground.</summary>
    Sky,
}

/// <summary>One thing a working part sends when something happens to it.</summary>
/// <param name="Event">What makes it send.</param>
/// <param name="Target">The name it is sent to.</param>
/// <param name="Input">What the target is told.</param>
/// <param name="Parameter">What goes with it, or empty.</param>
/// <param name="DelaySeconds">How long after the event it arrives.</param>
/// <param name="Times">How many times it is sent at all; 0 or less for every time.</param>
public sealed record LogicOutput(string Event, string Target, string Input, string Parameter = "", double DelaySeconds = 0, int Times = 0);

/// <summary>
/// One of a map's working parts, as its game made it and before any title's task: a door, a trap, a button, a trigger, a
/// ladder. In metres, Z up, as the rest of the scene.
/// </summary>
/// <remarks>
/// <para>
/// A part with a shape of its own (a door, a button, a breakable) keeps it in <see cref="Mesh"/>, in its own frame about
/// <see cref="Origin"/> -- it is not in the world's mesh, since it moves or goes. A part that is a volume keeps its boxes in
/// <see cref="Volume"/>, relative to <see cref="Origin"/>.
/// </para>
/// <para>
/// Its settings are in <see cref="Values"/>, by the names the map-logic tasks declare (<c>Wait</c>, <c>Speed</c>, <c>Axis</c>…):
/// lengths and speeds of things that slide in metres, of things that turn in degrees, times in seconds.
/// </para>
/// </remarks>
public sealed class ImportedLogic
{
    /// <summary>Gets what it is.</summary>
    public required LogicKind Kind { get; init; }

    /// <summary>Gets the class its game gave it (<c>func_door_rotating</c>…), for the editor and the report.</summary>
    public required string ClassName { get; init; }

    /// <summary>Gets or sets the name others send to; empty for none.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets where it stands, the point a swinging part turns about, in metres.</summary>
    public Vector3d Origin { get; set; }

    /// <summary>Gets or sets which way it is turned about Z, in radians: a ladder's way out from its wall.</summary>
    public double Yaw { get; set; }

    /// <summary>Gets or sets its own shape, in its own frame about <see cref="Origin"/>, or <see langword="null"/> for none.</summary>
    public ImportedMesh? Mesh { get; set; }

    /// <summary>Gets its boxes, relative to <see cref="Origin"/>, in metres.</summary>
    public List<(Vector3d Min, Vector3d Max)> Volume { get; } = [];

    /// <summary>Gets what it sends.</summary>
    public List<LogicOutput> Outputs { get; } = [];

    /// <summary>Gets the pieces it throws when it breaks, by their names in <see cref="ImportedScene.Shards"/>.</summary>
    public List<string> Shards { get; } = [];

    /// <summary>Gets its settings, by the names the map-logic tasks declare.</summary>
    public Dictionary<string, object> Values { get; } = new(StringComparer.Ordinal);
}
