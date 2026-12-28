using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.World;

/// <summary>How a placed model participates in collision, terrain grounding and permanent shelter.</summary>
public enum PlacementRole
{
    /// <summary>No special handling for this task type.</summary>
    Other,

    /// <summary>A character whose body is grounded separately from static geometry.</summary>
    Character,

    /// <summary>A vehicle with a moving collision body.</summary>
    Vehicle,

    /// <summary>A cinematic whose children are transient.</summary>
    CutScene,
}

/// <summary>Authored geometry and attachment behaviour, independent of the installed task handler.</summary>
public enum PlacementKind
{
    /// <summary>No special placement rules.</summary>
    Other,

    /// <summary>A character grounded separately from static geometry.</summary>
    Character,

    /// <summary>A road vehicle.</summary>
    Car,

    /// <summary>A helicopter.</summary>
    Helicopter,

    /// <summary>A fixed-wing aircraft.</summary>
    Plane,

    /// <summary>A train on a spline.</summary>
    Train,

    /// <summary>A transient cinematic hierarchy.</summary>
    CutScene,

    /// <summary>A moving door panel.</summary>
    Door,

    /// <summary>A fence with a single facing angle.</summary>
    Fence,

    /// <summary>A switch with separate pressed and released models.</summary>
    Switch,

    /// <summary>A moving lift.</summary>
    Elevator,

    /// <summary>A building with a sector tree.</summary>
    Building,

    /// <summary>An authored rigid prop.</summary>
    RigidObject,

    /// <summary>A line between two attachment points.</summary>
    Wire,

    /// <summary>A path that owns waypoints.</summary>
    Spline,

    /// <summary>A control point on a path.</summary>
    Waypoint,

    /// <summary>A mounted weapon.</summary>
    StationaryGun,

    /// <summary>A guard position controlling a mounted weapon.</summary>
    GunHolder,

    /// <summary>A camera with a separate lens and mount.</summary>
    SecurityCamera,

    /// <summary>An alarm lamp.</summary>
    AlarmLight,

    /// <summary>An alarm siren.</summary>
    Siren,

    /// <summary>A sound source controlled by a script expression.</summary>
    ConditionalSound,

    /// <summary>An interactive radio.</summary>
    Radio,

    /// <summary>An ammunition pickup.</summary>
    AmmoPickup,

    /// <summary>A weapon pickup.</summary>
    GunPickup,

    /// <summary>An item pickup with a script-defined model.</summary>
    GenericPickup,
}

/// <summary>Script identities shared by both titles' placement readers and task registrations.</summary>
/// <remarks>
/// A level may be read before a title registers handlers or with a replacement supplied by a mod.
/// The role belongs to the exact script type. In particular, the pistol and RPG soldier variants
/// do not belong to the three types the level loader grounds, and a vehicle controller is static.
/// </remarks>
public static class PlacementTaskTypes
{
    /// <summary>The car task.</summary>
    public const string Car = "Car";

    /// <summary>The helicopter task.</summary>
    public const string Heli = "Heli";

    /// <summary>The aircraft task.</summary>
    public const string Plane = "Plane";

    /// <summary>The train task.</summary>
    public const string Train = "Train";

    /// <summary>A building placement.</summary>
    public const string Building = "Building";

    /// <summary>The authored cinematic task.</summary>
    public const string CutScene = "CutScene";

    private static readonly Dictionary<string, PlacementKind> Kinds = new(StringComparer.Ordinal)
    {
        [PlayerTaskTypes.HumanPlayer] = PlacementKind.Character,
        [PlayerTaskTypes.HumanSoldier] = PlacementKind.Character,
        [PlayerTaskTypes.HumanSoldierFemale] = PlacementKind.Character,
        [Car] = PlacementKind.Car,
        [Heli] = PlacementKind.Helicopter,
        [Plane] = PlacementKind.Plane,
        [Train] = PlacementKind.Train,
        [CutScene] = PlacementKind.CutScene,
        ["Door"] = PlacementKind.Door,
        ["Fence"] = PlacementKind.Fence,
        [WorldScene.SwitchType] = PlacementKind.Switch,
        [ElevatorTask.TypeName] = PlacementKind.Elevator,
        [Building] = PlacementKind.Building,
        ["EditRigidObj"] = PlacementKind.RigidObject,
        ["Wire"] = PlacementKind.Wire,
        [WorldScene.SplineObjType] = PlacementKind.Spline,
        [WorldScene.SplineWaypointType] = PlacementKind.Waypoint,
        [WorldScene.StationaryGunType] = PlacementKind.StationaryGun,
        [WorldScene.GunHolderType] = PlacementKind.GunHolder,
        [WorldScene.SecurityCameraType] = PlacementKind.SecurityCamera,
        [WorldScene.AlarmLightType] = PlacementKind.AlarmLight,
        [WorldScene.SirenType] = PlacementKind.Siren,
        ["ConditionalSound"] = PlacementKind.ConditionalSound,
        ["Radio"] = PlacementKind.Radio,
        [PickupTask.AmmoTypeName] = PlacementKind.AmmoPickup,
        [PickupTask.GunTypeName] = PlacementKind.GunPickup,
        ["GenericPickup"] = PlacementKind.GenericPickup,
    };

    /// <summary>Resolves the placement even for a script read before task registration.</summary>
    /// <param name="task">A placement owner, ancestor or optional attachment.</param>
    /// <returns>The exact authored kind, or <see cref="PlacementKind.Other"/> for a missing or unknown task.</returns>
    public static PlacementKind KindOf(GameTask? task) =>
        task is { HasType: true } ? Kinds.GetValueOrDefault(task.Type.Name) : PlacementKind.Other;

    /// <summary>Gets the placement rules for a task, including a declaration without a compiled handler.</summary>
    /// <param name="task">The placement owner or one of its ancestors.</param>
    /// <returns>The role of the script type, or <see cref="PlacementRole.Other"/> for an untyped node.</returns>
    public static PlacementRole RoleOf(GameTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return KindOf(task) switch
        {
            PlacementKind.Character => PlacementRole.Character,
            PlacementKind.Car or PlacementKind.Helicopter or PlacementKind.Plane or PlacementKind.Train => PlacementRole.Vehicle,
            PlacementKind.CutScene => PlacementRole.CutScene,
            _ => PlacementRole.Other,
        };
    }
}
