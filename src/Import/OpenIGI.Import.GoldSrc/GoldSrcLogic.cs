using OpenIGI.Core.Numerics;
using OpenIGI.Import.Scene;
using OpenIGI.Import.Sources;

namespace OpenIGI.Import.GoldSrc;

/// <summary>
/// A Half-Life map's working parts -- doors, traps, fans, buttons, triggers, relays, breakables, trains, ladders -- read into
/// the scene's <see cref="ImportedLogic"/>, by what each class's keys and flags mean in the game that made it.
/// </summary>
/// <remarks>
/// <para>
/// <b>Wiring.</b> An entity sends to others through <c>target</c> (told to <c>Use</c>) and <c>killtarget</c> (told to
/// <c>Kill</c>), after its own <c>delay</c>; a <c>multi_manager</c> sends to every key it holds, each after its value in
/// seconds. Every <c>Use</c> in these games toggles what it reaches -- a door opens or shuts, a fan starts or stops, a push
/// switches -- which is what the tasks' <c>Use</c> does.
/// </para>
/// <para>
/// <b>Movement.</b> A door's way is its <c>angles</c> (<c>-1</c> up, <c>-2</c> down) and it travels its size that way less its
/// <c>lip</c>; a turning door or fan turns about Z, or X or Y as its flags say, by <c>distance</c> degrees or without end.
/// </para>
/// </remarks>
internal static class GoldSrcLogic
{
    /// <summary>The classes whose models become parts of their own, not the world's.</summary>
    public static readonly HashSet<string> OwnModels = new(StringComparer.OrdinalIgnoreCase)
    {
        "func_door", "func_door_rotating", "func_rotating", "func_button", "func_rot_button", "func_breakable", "func_train",
    };

    // Classes that do nothing a task needs to: the world, lights, starts, decoration and zones the scene keeps itself.
    private static readonly HashSet<string> Passive = new(StringComparer.OrdinalIgnoreCase)
    {
        "worldspawn", "light", "light_spot", "light_environment", "info_player_start", "info_player_deathmatch", "info_target",
        "info_null", "info_landmark", "info_map_parameters", "info_bomb_target", "info_hostage_rescue", "info_vip_start",
        "func_wall", "func_illusionary", "func_wall_toggle", "func_buyzone", "func_bomb_target", "func_hostage_rescue",
        "func_vip_safetyzone", "func_escapezone", "hostage_entity", "infodecal", "env_sound", "env_sprite", "env_glow",
        "func_conveyor", "func_detail",
    };

    private const double DefaultDoorWait = 0;

    /// <summary>Reads the parts.</summary>
    /// <param name="map">The map.</param>
    /// <param name="entities">Its entities.</param>
    /// <param name="scene">The scene they go into.</param>
    /// <param name="meshOf">Builds a model's own shape about a pivot: its model, its <c>origin</c>, the pivot, its entity.</param>
    public static void Read(Bsp30 map, IReadOnlyList<MapEntity> entities, ImportedScene scene, Func<int, Vector3d, Vector3d, MapEntity, ImportedMesh> meshOf)
    {
        foreach (MapEntity entity in entities)
        {
            string cls = entity.ClassName;
            ImportedLogic? part = cls.ToLowerInvariant() switch
            {
                "func_door" => Door(map, entity, meshOf),
                "func_door_rotating" => TurningDoor(map, entity, meshOf),
                "func_rotating" => Fan(map, entity, meshOf),
                "func_button" or "func_rot_button" => Button(map, entity, meshOf),
                "func_breakable" => Breakable(map, entity, meshOf),
                "func_train" => Train(map, entity, meshOf),
                "trigger_multiple" or "trigger_once" => Trigger(map, entity),
                "trigger_hurt" => Hurt(map, entity),
                "trigger_push" => Push(map, entity),
                "trigger_relay" => Relay(entity),
                "multi_manager" => Manager(entity),
                "path_corner" or "path_track" => PathPoint(entity),
                "func_ladder" => Ladder(map, entity),
                _ => null,
            };

            if (part is not null)
            {
                scene.Logic.Add(part);
                if (TouchTrigger(map, entity, part) is { } touch)
                {
                    scene.Logic.Add(touch);
                }
            }
            else if (!Passive.Contains(cls) && !cls.StartsWith("weapon_", StringComparison.OrdinalIgnoreCase) && !cls.StartsWith("ammo_", StringComparison.OrdinalIgnoreCase))
            {
                scene.Unsupported[cls] = scene.Unsupported.GetValueOrDefault(cls) + 1;
            }
        }
    }

    private static ImportedLogic? Door(Bsp30 map, MapEntity entity, Func<int, Vector3d, Vector3d, MapEntity, ImportedMesh> meshOf)
    {
        if (Model(map, entity) is not (int model, Vector3d min, Vector3d max, Vector3d originKey, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        Vector3d way = MoveDirection(entity);
        double travel = Travel(way, max - min, entity.Number("lip"));
        ImportedLogic door = Part(LogicKind.Mover, entity, pivot);
        door.Mesh = (flags & 8) != 0 ? NotSolid(meshOf(model, originKey, pivot, entity)) : meshOf(model, originKey, pivot, entity);
        door.Values["Kind"] = 0;
        door.Values["Axis"] = way;
        door.Values["Distance"] = Metres(travel);
        door.Values["Speed"] = Metres(Speed(entity, 100));
        door.Values["Wait"] = entity.Number("wait", DefaultDoorWait);
        door.Values["Start open"] = (flags & 1) != 0;
        door.Values["Toggle"] = (flags & 32) != 0;
        door.Values["Crush damage"] = entity.Number("dmg");
        Fires(door, entity, "OnFullyOpen");
        return door;
    }

    private static ImportedLogic? TurningDoor(Bsp30 map, MapEntity entity, Func<int, Vector3d, Vector3d, MapEntity, ImportedMesh> meshOf)
    {
        if (Model(map, entity) is not (int model, Vector3d min, Vector3d max, Vector3d originKey, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic door = Part(LogicKind.Mover, entity, pivot);
        door.Mesh = (flags & 8) != 0 ? NotSolid(meshOf(model, originKey, pivot, entity)) : meshOf(model, originKey, pivot, entity);
        door.Values["Kind"] = 1;
        door.Values["Axis"] = (flags & 64) != 0 ? new Vector3d(1, 0, 0) : (flags & 128) != 0 ? new Vector3d(0, 1, 0) : new Vector3d(0, 0, 1);
        door.Values["Distance"] = entity.Number("distance", 90) * ((flags & 2) != 0 ? -1 : 1);
        door.Values["Speed"] = Speed(entity, 100);
        door.Values["Wait"] = entity.Number("wait", DefaultDoorWait);
        door.Values["Start open"] = (flags & 1) != 0;
        door.Values["Toggle"] = (flags & 32) != 0;
        door.Values["Crush damage"] = entity.Number("dmg");
        Fires(door, entity, "OnFullyOpen");
        return door;
    }

    private static ImportedLogic? Fan(Bsp30 map, MapEntity entity, Func<int, Vector3d, Vector3d, MapEntity, ImportedMesh> meshOf)
    {
        if (Model(map, entity) is not (int model, _, _, Vector3d originKey, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic fan = Part(LogicKind.Mover, entity, pivot);
        ImportedMesh mesh = meshOf(model, originKey, pivot, entity);
        fan.Mesh = (flags & 64) != 0 ? NotSolid(mesh) : mesh;
        fan.Values["Kind"] = 2;
        Vector3d axis = (flags & 4) != 0 ? new Vector3d(1, 0, 0) : (flags & 8) != 0 ? new Vector3d(0, 1, 0) : new Vector3d(0, 0, 1);
        fan.Values["Axis"] = (flags & 2) != 0 ? -axis : axis;
        fan.Values["Speed"] = Speed(entity, 0);
        fan.Values["Spin-up time"] = (flags & 16) != 0 ? Math.Clamp(10.0 / Math.Max(1, entity.Number("fanfriction", 100)), 0.1, 10) : 0.0;
        fan.Values["Start open"] = (flags & 1) != 0;

        // A fan that hurts does so on touch, by a tenth of how fast it turns.
        fan.Values["Crush damage"] = (flags & 32) != 0 ? Speed(entity, 0) / 10.0 : 0.0;
        return fan;
    }

    private static ImportedLogic? Button(Bsp30 map, MapEntity entity, Func<int, Vector3d, Vector3d, MapEntity, ImportedMesh> meshOf)
    {
        if (Model(map, entity) is not (int model, Vector3d min, Vector3d max, Vector3d originKey, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic button = Part(LogicKind.Button, entity, pivot);
        button.Mesh = meshOf(model, originKey, pivot, entity);
        button.Volume.Add(Box(min - pivot, max - pivot, 2));
        bool moves = (flags & 1) == 0 && entity.ClassName.Equals("func_button", StringComparison.OrdinalIgnoreCase);
        Vector3d way = MoveDirection(entity);
        button.Values["Travel"] = moves ? way * Metres(Travel(way, max - min, entity.Number("lip", 4))) : Vector3d.Zero;
        button.Values["Travel speed"] = Metres(Speed(entity, 40));
        button.Values["Wait"] = entity.Number("wait", 1);
        button.Values["Toggle"] = (flags & 32) != 0;
        button.Values["Pressed by"] = (flags & 256) != 0 ? 2 : 1;
        Fires(button, entity, "OnPressed");
        return button;
    }

    private static ImportedLogic? Breakable(Bsp30 map, MapEntity entity, Func<int, Vector3d, Vector3d, MapEntity, ImportedMesh> meshOf)
    {
        if (Model(map, entity) is not (int model, _, _, Vector3d originKey, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic part = Part(LogicKind.Breakable, entity, pivot);
        part.Mesh = meshOf(model, originKey, pivot, entity);
        part.Values["Health"] = (flags & 1) != 0 ? 0.0 : Math.Max(0, entity.Number("health"));
        // As CBreakable::KeyValue reads it: no material is glass, one past the last is wood.
        part.Values["Material"] = entity.Int("material") is var material and >= 0 and <= 9 ? material : 1;
        part.Values["Breaks at a blow"] = (flags & 256) != 0;
        part.Values["Directed"] = string.Equals(entity.Get("explosion"), "directed", StringComparison.OrdinalIgnoreCase);
        if (entity.Get("gibmodel") is { Length: > 0 } gibs)
        {
            part.Values[GoldSrcShards.GibModelValue] = gibs;
        }

        // Where its pieces fly from: anywhere in its box (TE_BREAKMODEL's middle and size).
        if (part.Mesh.Vertices.Count > 0)
        {
            Vector3d low = new(part.Mesh.Vertices.Min(static v => v.Position.X), part.Mesh.Vertices.Min(static v => v.Position.Y), part.Mesh.Vertices.Min(static v => v.Position.Z));
            Vector3d high = new(part.Mesh.Vertices.Max(static v => v.Position.X), part.Mesh.Vertices.Max(static v => v.Position.Y), part.Mesh.Vertices.Max(static v => v.Position.Z));
            part.Values["Size"] = high - low;
            part.Values["Middle"] = (low + high) * 0.5;
        }
        Fires(part, entity, "OnBreak");
        return part;
    }

    private static ImportedLogic? Train(Bsp30 map, MapEntity entity, Func<int, Vector3d, Vector3d, MapEntity, ImportedMesh> meshOf)
    {
        if (Model(map, entity) is not (int model, _, _, Vector3d originKey, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic train = Part(LogicKind.Mover, entity, pivot);
        ImportedMesh mesh = meshOf(model, originKey, pivot, entity);
        train.Mesh = (flags & 8) != 0 ? NotSolid(mesh) : mesh;
        train.Values["Kind"] = 3;
        train.Values["Speed"] = Metres(Speed(entity, 100));
        train.Values["Path"] = entity.Get("target") ?? string.Empty;
        train.Values["Crush damage"] = entity.Number("dmg", 2);

        // A train no one names runs from the start; a named one waits to be told.
        train.Values["Start open"] = string.IsNullOrEmpty(entity.Get("targetname"));
        return train;
    }

    private static ImportedLogic? Trigger(Bsp30 map, MapEntity entity)
    {
        if (Model(map, entity) is not (_, Vector3d min, Vector3d max, _, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic trigger = Part(LogicKind.Trigger, entity, pivot);
        trigger.Volume.Add(Box(min - pivot, max - pivot, 0));
        bool once = entity.ClassName.Equals("trigger_once", StringComparison.OrdinalIgnoreCase);
        double wait = entity.Number("wait");
        trigger.Values["Wait"] = once || wait < 0 ? -1.0 : wait == 0 ? 0.2 : wait;
        trigger.Values["Activators"] = ((flags & 2) != 0 ? 0 : 1) | ((flags & 1) != 0 ? 2 : 0);
        Fires(trigger, entity, "OnTrigger");
        return trigger;
    }

    private static ImportedLogic? Hurt(Bsp30 map, MapEntity entity)
    {
        if (Model(map, entity) is not (_, Vector3d min, Vector3d max, _, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic hurt = Part(LogicKind.Hurt, entity, pivot);
        hurt.Volume.Add(Box(min - pivot, max - pivot, 0));

        // The game hurts every half second by half its dmg: dmg a second. A dmg below nought heals, which a task does not.
        hurt.Values["Damage per second"] = Math.Max(0, entity.Number("dmg", 10));
        hurt.Values["Kind"] = DamageKind(entity.Int("damagetype"));
        hurt.Values["Enabled"] = (flags & 2) == 0;
        return hurt;
    }

    private static ImportedLogic? Push(Bsp30 map, MapEntity entity)
    {
        if (Model(map, entity) is not (_, Vector3d min, Vector3d max, _, Vector3d pivot))
        {
            return null;
        }

        int flags = entity.Int("spawnflags");
        ImportedLogic push = Part(LogicKind.Push, entity, pivot);
        push.Volume.Add(Box(min - pivot, max - pivot, 0));
        push.Values["Velocity"] = MoveDirection(entity) * Metres(Speed(entity, 100));
        push.Values["Once"] = (flags & 1) != 0;
        push.Values["Enabled"] = (flags & 2) == 0;
        return push;
    }

    private static ImportedLogic Relay(MapEntity entity)
    {
        ImportedLogic relay = Part(LogicKind.Relay, entity, entity.Point("origin") ?? Vector3d.Zero);
        relay.Values["Once"] = (entity.Int("spawnflags") & 1) != 0;
        Fires(relay, entity, "OnTrigger");
        return relay;
    }

    // Every key a multi_manager holds but its own names a target, sent to after the key's value in seconds; a repeated
    // target is written name#2, name#3.
    private static ImportedLogic Manager(MapEntity entity)
    {
        ImportedLogic manager = Part(LogicKind.Relay, entity, entity.Point("origin") ?? Vector3d.Zero);
        string[] own = ["classname", "targetname", "origin", "spawnflags", "wait"];
        foreach ((string key, string value) in entity.Keys)
        {
            if (own.Contains(key, StringComparer.OrdinalIgnoreCase)
                || !double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double delay))
            {
                continue;
            }

            int hash = key.IndexOf('#', StringComparison.Ordinal);
            manager.Outputs.Add(new LogicOutput("OnTrigger", hash > 0 ? key[..hash] : key, "Use", DelaySeconds: Math.Max(0, delay)));
        }

        return manager;
    }

    private static ImportedLogic PathPoint(MapEntity entity)
    {
        ImportedLogic point = Part(LogicKind.PathPoint, entity, entity.Point("origin") ?? Vector3d.Zero);
        point.Values["Next"] = entity.Get("target") ?? string.Empty;
        point.Values["Speed"] = Metres(entity.Number("speed"));
        point.Values["Wait"] = entity.Number("wait");
        if (entity.Get("message") is { Length: > 0 } fired)
        {
            point.Outputs.Add(new LogicOutput("OnPass", fired, "Use"));
        }

        return point;
    }

    private static ImportedLogic? Ladder(Bsp30 map, MapEntity entity)
    {
        if (Model(map, entity) is not (_, Vector3d min, Vector3d max, _, Vector3d pivot))
        {
            return null;
        }

        ImportedLogic ladder = Part(LogicKind.Ladder, entity, pivot);
        ladder.Volume.Add(Box(min - pivot, max - pivot, 0));
        return ladder;
    }

    // A door no one names opens as a body walks into it -- or, flagged "use only", as a body looking at it presses the use key:
    // a trigger, or a button with no model, round it 16 units larger tells it to. The door takes a name for it, from its model.
    private static ImportedLogic? TouchTrigger(Bsp30 map, MapEntity entity, ImportedLogic door)
    {
        if (door.Kind != LogicKind.Mover || door.Name.Length > 0
            || !entity.ClassName.StartsWith("func_door", StringComparison.OrdinalIgnoreCase)
            || Model(map, entity) is not (int model, Vector3d min, Vector3d max, _, Vector3d pivot))
        {
            return null;
        }

        door.Name = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{entity.ClassName}_{model}");
        bool useOnly = (entity.Int("spawnflags") & 256) != 0;
        ImportedLogic opener = new()
        {
            Kind = useOnly ? LogicKind.Button : LogicKind.Trigger,
            ClassName = useOnly ? "func_door (use)" : "func_door (touch)",
            Origin = Metres(pivot),
        };
        opener.Volume.Add(Box(min - pivot, max - pivot, 16));
        if (useOnly)
        {
            opener.Values["Pressed by"] = 1;
            opener.Values["Wait"] = 0.5;
            opener.Outputs.Add(new LogicOutput("OnPressed", door.Name, "Use"));
        }
        else
        {
            opener.Values["Wait"] = 1.0;
            opener.Values["Activators"] = 3;
            opener.Outputs.Add(new LogicOutput("OnTrigger", door.Name, "Use"));
        }

        return opener;
    }

    // A part of an entity, standing at a point in map units.
    private static ImportedLogic Part(LogicKind kind, MapEntity entity, Vector3d pivot) =>
        new() { Kind = kind, ClassName = entity.ClassName, Name = entity.Get("targetname") ?? string.Empty, Origin = Metres(pivot) };

    // What an entity sends as an event: target told to Use, killtarget told to Kill, both after its delay.
    private static void Fires(ImportedLogic part, MapEntity entity, string evt)
    {
        double delay = Math.Max(0, entity.Number("delay"));
        if (entity.Get("target") is { Length: > 0 } target)
        {
            part.Outputs.Add(new LogicOutput(evt, target, "Use", DelaySeconds: delay));
        }

        if (entity.Get("killtarget") is { Length: > 0 } kill)
        {
            part.Outputs.Add(new LogicOutput(evt, kill, "Kill", DelaySeconds: delay));
        }
    }

    // The model an entity names, its bounds in map units, its origin key and the point it turns about.
    private static (int Model, Vector3d Min, Vector3d Max, Vector3d OriginKey, Vector3d Pivot)? Model(Bsp30 map, MapEntity entity)
    {
        if (entity.Get("model") is not ['*', .. string digits]
            || !int.TryParse(digits, System.Globalization.CultureInfo.InvariantCulture, out int index)
            || index <= 0 || index >= map.Models.Length)
        {
            return null;
        }

        BspModel model = map.Models[index];
        Vector3d originKey = entity.Point("origin") ?? Vector3d.Zero;
        Vector3d min = model.Min + originKey, max = model.Max + originKey;
        Vector3d pivot = entity.Point("origin") is { } origin ? origin : (min + max) * 0.5;
        return (index, min, max, originKey, pivot);
    }

    // The way a door, a button or a push moves: its angles' forward, or straight up or down for the angles -1 and -2.
    private static Vector3d MoveDirection(MapEntity entity)
    {
        double[] angles = entity.Numbers("angles");
        double pitch = angles is [double p, ..] ? p : 0;
        double yaw = angles is [_, double y, ..] ? y : entity.Number("angle");
        if (angles.Length == 0 || (pitch == 0 && yaw is -1 or -2))
        {
            if (yaw == -1)
            {
                return new Vector3d(0, 0, 1);
            }

            if (yaw == -2)
            {
                return new Vector3d(0, 0, -1);
            }
        }

        double rp = pitch * Math.PI / 180, ry = yaw * Math.PI / 180;
        return new Vector3d(Math.Cos(rp) * Math.Cos(ry), Math.Cos(rp) * Math.Sin(ry), -Math.Sin(rp));
    }

    // How far a door or a button goes: its size along its way, less two, less its lip.
    private static double Travel(Vector3d way, Vector3d size, double lip) =>
        Math.Max(0, (Math.Abs(way.X * (size.X - 2)) + Math.Abs(way.Y * (size.Y - 2)) + Math.Abs(way.Z * (size.Z - 2))) - lip);

    private static double Speed(MapEntity entity, double fallback) => entity.Number("speed") is > 0 and var speed ? speed : fallback;

    private static (Vector3d, Vector3d) Box(Vector3d min, Vector3d max, double grow) =>
        (Metres(min - new Vector3d(grow)), Metres(max + new Vector3d(grow)));

    // The game's damage bits: burning and slow burning, freezing and slow freezing, poison, nerve gas, radiation, acid, drowning, falls.
    private static int DamageKind(int bits) =>
        (bits & (8 | 2097152)) != 0 ? 2
        : (bits & (16 | 4194304)) != 0 ? 1
        : (bits & (65536 | 131072 | 262144 | 1048576)) != 0 ? 3
        : (bits & 16384) != 0 ? 5
        : (bits & 32) != 0 ? 4
        : 0;

    private static ImportedMesh NotSolid(ImportedMesh mesh)
    {
        mesh.Collision.Clear();
        return mesh;
    }

    private static Vector3d Metres(Vector3d units) => units * GoldSrcMapReader.MetresPerUnit;

    private static double Metres(double units) => units * GoldSrcMapReader.MetresPerUnit;
}
