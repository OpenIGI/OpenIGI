using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.MapLogic;
using OpenIGI.Import.Scene;
using static OpenIGI.Editor.Core.Missions.MissionTaskValues;

namespace OpenIGI.Import.Igi1;

/// <summary>
/// Writes a map's working parts into the mission as map-logic tasks: one a part, each named as the map named it, sending what
/// the map sent, under one container.
/// </summary>
/// <remarks>
/// Each type is declared from <see cref="MapLogicTypes.Parameters"/>, the same list the tasks read, so a mission written here
/// loads as the game reads it. Lengths, and the speeds of things that slide, go into level units; angles stay degrees.
/// </remarks>
public static class Igi1LogicBuilder
{
    /// <summary>The label of the container the parts go in.</summary>
    public const string ContainerLabel = "Map logic";

    private static readonly Dictionary<LogicKind, string> TypeOf = new()
    {
        [LogicKind.Trigger] = MapLogicTypes.Trigger,
        [LogicKind.Hurt] = MapLogicTypes.Hurt,
        [LogicKind.Push] = MapLogicTypes.Push,
        [LogicKind.Button] = MapLogicTypes.Button,
        [LogicKind.Relay] = MapLogicTypes.Relay,
        [LogicKind.Timer] = MapLogicTypes.Timer,
        [LogicKind.Mover] = MapLogicTypes.Mover,
        [LogicKind.Breakable] = MapLogicTypes.Breakable,
        [LogicKind.Ladder] = MapLogicTypes.Ladder,
        [LogicKind.PathPoint] = MapLogicTypes.PathPoint,
        [LogicKind.Sky] = MapLogicTypes.Sky,
    };

    /// <summary>Writes the parts.</summary>
    /// <param name="document">The mission.</param>
    /// <param name="scene">The scene they come from.</param>
    /// <param name="frame">Where the map stands in the level.</param>
    /// <param name="models">The model each part with a shape of its own places, by its index in the scene's logic.</param>
    /// <returns>How many tasks were written.</returns>
    /// <param name="shards">The model of each piece a breakable throws, by the piece's name in the scene; none for no pieces.</param>
    public static int Write(
        MissionDocument document,
        ImportedScene scene,
        Igi1WorldFrame frame,
        IReadOnlyDictionary<int, string> models,
        IReadOnlyDictionary<string, string>? shards = null)
    {
        shards ??= new Dictionary<string, string>();
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(models);
        if (scene.Logic.Count == 0)
        {
            return 0;
        }

        foreach (string type in scene.Logic.Select(static l => TypeOf[l.Kind]).Distinct())
        {
            document.Declare(Declaration(type));
        }

        MissionTask container = new("Container", ContainerLabel);
        document.Insert(container, new TaskLocation(null, document.Statements.Count));
        for (int i = 0; i < scene.Logic.Count; i++)
        {
            ImportedLogic part = scene.Logic[i];
            MissionTask task = New(document, TypeOf[part.Kind], Label(part), -1);
            Vector3d at = frame.ToUnits(part.Origin);
            Set(document, task, MapLogicTypes.PositionParameter, at.X, at.Y, at.Z);
            Set(document, task, MapLogicTypes.OrientationParameter, 0, 0, part.Yaw);
            Text(document, task, MapLogicTypes.NameParameter, part.Name);
            Text(document, task, MapLogicTypes.OutputsParameter, MapOutput.FormatAll(part.Outputs.Select(static o =>
                new MapOutput(o.Event, o.Target, o.Input, o.Parameter, o.DelaySeconds, o.Times))));
            if (models.TryGetValue(i, out string? model))
            {
                Text(document, task, MapLogicTypes.ModelParameter, model);
            }

            if (part.Shards.Count > 0)
            {
                Text(document, task, "Shard models", string.Join(' ', part.Shards.Where(shards.ContainsKey).Select(s => shards[s])));
            }

            if (part.Volume.Count > 0)
            {
                Text(document, task, MapLogicTypes.VolumeParameter, new MapVolume(part.Volume.Select(static b => (Units(b.Min), Units(b.Max)))).Format());
            }

            // A declared parameter no value is written for starts at nought: a part works unless the map says it starts off.
            if (!part.Values.ContainsKey(MapLogicTypes.EnabledParameter))
            {
                SetValue(document, task, MapLogicTypes.EnabledParameter, true);
            }

            foreach ((string name, object value) in part.Values)
            {
                SetValue(document, task, name, InLevelUnits(part, name, value));
            }

            document.Insert(task, new TaskLocation(container, container.Children.Count));
        }

        return scene.Logic.Count;
    }

    /// <summary>Gets a map-logic type's declaration, as a mission writes it.</summary>
    /// <param name="type">The type's name.</param>
    /// <returns>Its declaration.</returns>
    public static TaskDeclaration Declaration(string type) =>
        new(type, [.. MapLogicTypes.Parameters[type].Select(static p => new TaskParameterDeclaration(p.Name, ScriptParamTypeInfo.GetName(p.Type)))]);

    // What the editor shows a part as: its class, and its name where it has one.
    private static string Label(ImportedLogic part) => part.Name.Length > 0 ? $"{part.ClassName} {part.Name}" : part.ClassName;

    // Lengths and the speeds of things that slide or travel go into level units; turns stay in degrees.
    private static object InLevelUnits(ImportedLogic part, string name, object value)
    {
        bool slides = part.Kind is LogicKind.Mover && part.Values.TryGetValue("Kind", out object? kind) && kind is 0 or 3;
        bool length = name switch
        {
            "Distance" or "Speed" => slides || part.Kind is LogicKind.PathPoint,
            "Travel" or "Travel speed" or "Velocity" or "Foot" or "Head" or "Width" or "Size" or "Middle" => true,
            _ => false,
        };

        return !length ? value : value switch
        {
            Vector3d v => Units(v),
            double d => d * Igi1WorldFrame.UnitsPerMetre,
            _ => value,
        };
    }

    private static void SetValue(MissionDocument document, MissionTask task, string name, object value)
    {
        switch (value)
        {
            case string text:
                Text(document, task, name, text);
                break;
            case bool flag:
                Set(document, task, name, flag ? 1 : 0);
                break;
            case int whole:
                Set(document, task, name, whole);
                break;
            case double number:
                Set(document, task, name, number);
                break;
            case Vector3d v:
                Set(document, task, name, v.X, v.Y, v.Z);
                break;
        }
    }

    private static Vector3d Units(Vector3d metres) => metres * Igi1WorldFrame.UnitsPerMetre;
}
