using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Missions;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>The mission's objects: finding them, reading them, and making, changing, moving, copying and deleting them.</summary>
public static class ObjectTools
{
    private const string Group = "objects";

    /// <summary>How far above a point the ground is looked for from, when an object is stood on it.</summary>
    private const double DropFromMetres = 60;

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "objects_find",
            Group,
            ToolEffect.Reads,
            "Finds objects of the open mission. Every filter is optional and they combine. Returns each object's ref (use it to name the object in other tools), type, label, id, position in metres and parent. Near a point, the nearest come first.",
            Object(
                null,
                ("type", String("Task type, exact (HumanSoldier) or a part of it (Soldier)."), false),
                ("label", String("A part of the label, any case."), false),
                ("near", Array("A point in metres, [x east, y north] (distance across the ground) or [x, y, z up]; with 'radius', only objects within it.", Number("metres")), false),
                ("radius", Number("Metres from 'near' (default 50)."), false),
                ("under", ObjectRef("Only objects inside this one (a Container, a building)."), false),
                ("parameter", String("Only objects with a parameter whose value contains this text (a model name, a text key)."), false),
                ("limit", Integer("At most this many (default 100)."), false),
                ("offset", Integer("Skip this many, to page through (default 0)."), false)),
            Find);

        yield return new FunctionTool(
            "object_get",
            Group,
            ToolEffect.Reads,
            "Reads objects in full: every parameter with its value and unit (positions in metres, angles in degrees), and their children.",
            Object(null, ("refs", Array("The objects.", ObjectRef()), true)),
            static (c, a) =>
            {
                JsonArray objects = [.. a.Strings("refs").Select(r => (JsonNode)ObjectJson.Full(c, c.Resolve(r)))];
                return new ToolOutcome($"{objects.Count} object(s).", new JsonObject { ["objects"] = objects });
            });

        yield return new FunctionTool(
            "objects_create",
            Group,
            ToolEffect.Edits,
            "Makes objects, all as one undoable step. Each needs a 'type' the mission declares (see task_types); its parameters start at zero and are set from 'parameters' by name, in the units task_type gives. "
            + "'position' is metres; 'onGround' stands it on the surface below (ground, floor or roof) plus 'heightAboveGround'. 'rotation' is degrees [x, y, z] and 'heading' degrees about the up axis. "
            + "'withId' gives it the lowest free script id, which logic and scripts need to find it. 'parent' puts it inside another object (a Container), otherwise at the top level.",
            Object(
                null,
                ("objects", Array("What to make.", CreateSpec()), true)),
            Create);

        yield return new FunctionTool(
            "objects_set",
            Group,
            ToolEffect.Edits,
            "Changes objects' parameters, labels and ids, all as one undoable step. Values are in the units object_get shows; a value written as a script expression is given as {\"expr\": \"...\"}.",
            Object(
                null,
                ("changes", Array("One entry per object.", Object(
                    null,
                    ("ref", ObjectRef(), true),
                    ("parameters", Map("Parameter name to its new value.", Any("The value.")), false),
                    ("label", String("A new label."), false),
                    ("id", Integer("A new script id (0..4095), or -1 for none."), false))), true)),
            Set);

        yield return new FunctionTool(
            "objects_place",
            Group,
            ToolEffect.Edits,
            "Moves and turns objects, as one undoable step: to a 'position' in metres, or by an 'offset'; 'onGround' stands each on the surface below; 'rotation' degrees [x, y, z] or 'heading' degrees about up; 'face' turns each to look at a point.",
            Object(
                null,
                ("refs", Array("The objects.", ObjectRef()), true),
                ("position", Vector3("Where to, in metres."), false),
                ("offset", Vector3("How far to move, in metres."), false),
                ("onGround", Boolean("Stand on the surface below."), false),
                ("heightAboveGround", Number("Metres above that surface (default 0)."), false),
                ("rotation", Vector3("Degrees about x, y and z."), false),
                ("heading", Number("Degrees about the up axis; 0 faces +y (north), 90 faces -x (west)."), false),
                ("face", Vector3("A point in metres to turn towards (about the up axis)."), false)),
            Place);

        yield return new FunctionTool(
            "objects_delete",
            Group,
            ToolEffect.Edits,
            "Deletes objects and everything inside them, as one undoable step.",
            Object(null, ("refs", Array("The objects.", ObjectRef()), true)),
            Delete);

        yield return new FunctionTool(
            "objects_duplicate",
            Group,
            ToolEffect.Edits,
            "Copies an object (and what is inside it) 'count' times, each 'offset' metres further on, beside the original. Copies have no script id unless 'withIds' gives each a free one.",
            Object(
                null,
                ("ref", ObjectRef(), true),
                ("count", Integer("How many copies (default 1)."), false),
                ("offset", Vector3("Metres between each copy and the one before (default [0,0,0])."), false),
                ("withIds", Boolean("Give each copy a free script id."), false)),
            Duplicate);

        yield return new FunctionTool(
            "objects_reparent",
            Group,
            ToolEffect.Edits,
            "Moves objects into another object (a Container), or to the top level when 'parent' is not given.",
            Object(
                null,
                ("refs", Array("The objects.", ObjectRef()), true),
                ("parent", ObjectRef("The new parent, or leave out for the top level."), false)),
            Reparent);

        yield return new FunctionTool(
            "selection_set",
            Group,
            ToolEffect.Acts,
            "Selects objects in the editor and frames the first in the view, so the person watching sees them.",
            Object(null, ("refs", Array("The objects; empty to clear.", ObjectRef()), true)),
            static (c, a) =>
            {
                List<MissionTask> tasks = [.. a.Strings("refs").Select(c.Resolve)];
                c.Session.Selection = tasks;
                if (tasks.Count > 0)
                {
                    c.Session.Reveal(tasks[0]);
                }

                return new ToolOutcome($"Selected {tasks.Count} object(s).");
            });
    }

    private static JsonObject CreateSpec() => Object(
        null,
        ("type", String("The task type."), true),
        ("label", String("Its label (the name shown and used by logic); defaults to the type."), false),
        ("parent", ObjectRef("An object to put it inside, or leave out for the top level."), false),
        ("position", Vector3("Metres [x east, y north, z up]."), false),
        ("onGround", Boolean("Stand it on the surface below 'position'."), false),
        ("heightAboveGround", Number("Metres above that surface."), false),
        ("rotation", Vector3("Degrees about x, y and z."), false),
        ("heading", Number("Degrees about the up axis."), false),
        ("parameters", Map("Parameter name to value.", Any("The value.")), false),
        ("withId", Boolean("Give it the lowest free script id (default: yes for a type script conditions can read, such as AreaActivate, Door or Terminal; no otherwise)."), false),
        ("id", Integer("Give it this script id."), false));

    private static ToolOutcome Find(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        IEnumerable<MissionTask> tasks = arguments.OptionalString("under") is { } under
            ? context.Resolve(under).SelfAndSubtree().Skip(1)
            : document.EnumerateTasks();
        if (arguments.OptionalString("type") is { } type)
        {
            tasks = tasks.Where(t => t.TypeName.Equals(type, StringComparison.Ordinal) || t.TypeName.Contains(type, StringComparison.OrdinalIgnoreCase));
        }

        if (arguments.OptionalString("label") is { } label)
        {
            tasks = tasks.Where(t => t.Label.Contains(label, StringComparison.OrdinalIgnoreCase));
        }

        if (arguments.OptionalString("parameter") is { } text)
        {
            tasks = tasks.Where(t => t.Parameters.Any(p => ParameterCodec.Read(p)?.ToJsonString().Contains(text, StringComparison.OrdinalIgnoreCase) == true));
        }

        if (arguments.Has("near"))
        {
            // [x, y] measures across the ground only; [x, y, z] measures straight through.
            double[] near = ToolArguments.Numbers(arguments.Json["near"], "near");
            if (near.Length is not (2 or 3))
            {
                throw new ToolException("'near' is a point [x, y] or [x, y, z] in metres.");
            }

            double radius = arguments.OptionalNumber("radius") ?? 50;
            double Distance(Vector3d at) => Math.Sqrt(((at.X - near[0]) * (at.X - near[0])) + ((at.Y - near[1]) * (at.Y - near[1]))
                + (near.Length == 3 ? (at.Z - near[2]) * (at.Z - near[2]) : 0));
            tasks = tasks
                .Select(t => (Task: t, At: TaskPlacement.PositionMetres(t)))
                .Where(p => p.At is { } at && Distance(at) <= radius)
                .OrderBy(p => Distance(p.At!.Value))
                .Select(static p => p.Task);
        }

        List<MissionTask> found = [.. tasks];
        int offset = arguments.OptionalInteger("offset") ?? 0;
        int limit = arguments.OptionalInteger("limit") ?? 100;
        JsonArray page = [.. found.Skip(offset).Take(limit).Select(t => (JsonNode)ObjectJson.Brief(context, t))];
        return new ToolOutcome(
            found.Count > offset + page.Count ? $"{found.Count} found; showing {offset + 1}–{offset + page.Count}." : $"{found.Count} found.",
            new JsonObject { ["total"] = found.Count, ["objects"] = page });
    }

    private static ToolOutcome Create(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        HashSet<int> used = MissionIds.Used(document);
        JsonArray made = [];
        foreach (ToolArguments spec in arguments.Objects("objects"))
        {
            made.Add((JsonNode)ObjectJson.Brief(context, CreateOne(context, document, used, spec)));
        }

        return new ToolOutcome($"Made {made.Count} object(s).", new JsonObject { ["objects"] = made });
    }

    /// <summary>Makes one object as objects_create describes it, as a step of the current call.</summary>
    /// <param name="context">The context.</param>
    /// <param name="document">The mission.</param>
    /// <param name="used">The script ids in use, which an id given is added to.</param>
    /// <param name="spec">The object: type, label, parent, position, onGround, heightAboveGround, rotation, heading, parameters, withId, id.</param>
    /// <returns>The object.</returns>
    internal static MissionTask CreateOne(AutomationContext context, MissionDocument document, HashSet<int> used, ToolArguments spec)
    {
        string type = spec.String("type");
        MissionTask task = new(type, spec.OptionalString("label") ?? type);
        if (!document.ApplyDeclaration(task))
        {
            throw new ToolException($"This mission declares no type '{type}'. Declared types: {string.Join(", ", document.Declarations.Keys.Order(StringComparer.Ordinal).Take(80))}.");
        }

        if (spec.OptionalInteger("id") is { } id)
        {
            task.Id = used.Add(id) ? id : throw new ToolException($"Script id {id} is taken.");
        }
        else if (spec.Has("withId") ? spec.Boolean("withId") : context.Session.Vocabulary?.TaskFields.ContainsKey(type) == true)
        {
            task.Id = MissionIds.Free(used) ?? throw new ToolException("The mission's id table is full.");
            used.Add(task.Id);
        }

        foreach ((string name, JsonNode? value) in spec.OptionalObject("parameters") ?? [])
        {
            MissionParameter parameter = ParameterOf(task, name);
            IReadOnlyList<Scripting.Qsc.QscExpression> written = ParameterCodec.Write(parameter, value);
            parameter.Arguments.Clear();
            parameter.Arguments.AddRange(written);
        }

        MissionTask? parent = context.ResolveOptional(spec.OptionalString("parent"));
        TaskLocation location = parent is null ? new TaskLocation(null, document.Statements.Count) : new TaskLocation(parent, parent.Children.Count);
        context.History.Execute(new InsertTaskCommand(document, task, location));
        ApplyPlacement(context, document, task, spec);
        return task;
    }

    private static ToolOutcome Set(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        int changed = 0;
        foreach (ToolArguments change in arguments.Objects("changes"))
        {
            MissionTask task = context.Resolve(change.String("ref"));
            foreach ((string name, JsonNode? value) in change.OptionalObject("parameters") ?? [])
            {
                MissionParameter parameter = ParameterOf(task, name);
                context.History.Execute(new SetParameterCommand(document, task, parameter.Name, ParameterCodec.Write(parameter, value)));
            }

            if (change.Has("label") || change.Has("id"))
            {
                int id = change.OptionalInteger("id") ?? task.Id;
                if (id >= 0 && id != task.Id && document.EnumerateTasks().Any(t => t.Id == id))
                {
                    throw new ToolException($"Script id {id} is taken.");
                }

                context.History.Execute(new SetIdentityCommand(document, task, change.OptionalString("label") ?? task.Label, id));
            }

            changed++;
        }

        return new ToolOutcome($"Changed {changed} object(s).");
    }

    private static ToolOutcome Place(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        JsonArray placed = [];
        foreach (string reference in arguments.Strings("refs"))
        {
            MissionTask task = context.Resolve(reference);
            ApplyPlacement(context, document, task, arguments);
            placed.Add((JsonNode)ObjectJson.Brief(context, task));
        }

        return new ToolOutcome($"Placed {placed.Count} object(s).", new JsonObject { ["objects"] = placed });
    }

    // Position, ground, offset and turning from the same argument names wherever an object is placed.
    private static void ApplyPlacement(AutomationContext context, MissionDocument document, MissionTask task, ToolArguments spec)
    {
        bool moves = spec.Has("position") || spec.Has("offset") || spec.Boolean("onGround");
        if (moves)
        {
            MissionParameter position = TaskPlacement.Position(task)
                ?? throw new ToolException($"{task.TypeName} '{task.Label}' has no position to set.");
            Vector3d at = spec.OptionalVector("position") ?? TaskPlacement.PositionMetres(task)
                ?? throw new ToolException($"'{task.Label}' has a position written as an expression; give 'position' outright.");
            at += spec.OptionalVector("offset") ?? Vector3d.Zero;
            if (spec.Boolean("onGround"))
            {
                double ground = context.World.SurfaceBelow(at + new Vector3d(0, 0, DropFromMetres), DropFromMetres * 4)
                    ?? context.World.GroundHeight(at.X, at.Y)
                    ?? throw new ToolException($"There is no ground under [{at.X:0.##}, {at.Y:0.##}] to stand '{task.Label}' on (or this host cannot tell).");
                at = new Vector3d(at.X, at.Y, ground + (spec.OptionalNumber("heightAboveGround") ?? 0));
            }

            context.History.Execute(SetParameterCommand.Numbers(document, task, position.Name, [WorldUnits.FromMetres(at.X), WorldUnits.FromMetres(at.Y), WorldUnits.FromMetres(at.Z)]));
        }

        double? heading = spec.OptionalNumber("heading");
        if (spec.OptionalVector("face") is { } target && TaskPlacement.PositionMetres(task) is { } from)
        {
            // A heading of 0 faces +y; turning anticlockwise seen from above, as the engine's gamma does.
            heading = Math.Atan2(-(target.X - from.X), target.Y - from.Y) * (180.0 / Math.PI);
        }

        Vector3d? rotation = spec.OptionalVector("rotation");
        if (heading is null && rotation is null)
        {
            return;
        }

        MissionParameter orientation = TaskPlacement.Orientation(task)
            ?? throw new ToolException($"{task.TypeName} '{task.Label}' cannot be turned: it has no orientation.");
        double[] radians = orientation.Arguments.Count == 1
            ? [ToRadians(heading ?? rotation!.Value.Z)]
            : rotation is { } r
                ? [ToRadians(r.X), ToRadians(r.Y), ToRadians(heading ?? r.Z)]
                : [.. Current(orientation, 3).Take(2), ToRadians(heading!.Value)];
        context.History.Execute(SetParameterCommand.Numbers(document, task, orientation.Name, radians));
    }

    private static double[] Current(MissionParameter parameter, int count) =>
        parameter.TryGetNumbers(out double[] values) && values.Length == count ? values : new double[count];

    private static double ToRadians(double degrees) => degrees * (Math.PI / 180.0);

    private static ToolOutcome Delete(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        List<MissionTask> tasks = [.. arguments.Strings("refs").Select(context.Resolve).Distinct()];

        // Something inside another that is deleted goes with it.
        HashSet<MissionTask> chosen = [.. tasks];
        List<MissionTask> tops = [.. tasks.Where(t => !Ancestors(t).Any(chosen.Contains))];
        foreach (MissionTask task in tops)
        {
            context.History.Execute(new RemoveTaskCommand(document, task));
        }

        return new ToolOutcome($"Deleted {tops.Count} object(s) and what was inside them.");
    }

    private static ToolOutcome Duplicate(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask original = context.Resolve(arguments.String("ref"));
        int count = Math.Clamp(arguments.OptionalInteger("count") ?? 1, 1, 500);
        Vector3d step = arguments.OptionalVector("offset") ?? Vector3d.Zero;
        HashSet<int> used = MissionIds.Used(document);
        TaskLocation at = document.Locate(original);
        JsonArray made = [];
        for (int i = 1; i <= count; i++)
        {
            MissionTask copy = original.Clone();
            if (arguments.Boolean("withIds"))
            {
                copy.Id = MissionIds.Free(used) ?? throw new ToolException("The mission's id table is full.");
                used.Add(copy.Id);
            }

            if (TaskPlacement.PositionMetres(original) is { } from && TaskPlacement.Position(copy) is { } position)
            {
                Vector3d to = from + (step * i);
                position.SetNumbers([WorldUnits.FromMetres(to.X), WorldUnits.FromMetres(to.Y), WorldUnits.FromMetres(to.Z)]);
            }

            context.History.Execute(new InsertTaskCommand(document, copy, at with { Index = at.Index + i }));
            made.Add((JsonNode)ObjectJson.Brief(context, copy));
        }

        return new ToolOutcome($"Made {made.Count} copies of '{original.Label}'.", new JsonObject { ["objects"] = made });
    }

    private static ToolOutcome Reparent(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask? parent = context.ResolveOptional(arguments.OptionalString("parent"));
        int moved = 0;
        foreach (MissionTask task in arguments.Strings("refs").Select(context.Resolve))
        {
            if (parent is not null && (ReferenceEquals(parent, task) || Ancestors(parent).Contains(task)))
            {
                throw new ToolException($"'{task.Label}' cannot go inside itself or something inside it.");
            }

            TaskLocation to = parent is null ? new TaskLocation(null, document.Statements.Count) : new TaskLocation(parent, parent.Children.Count);
            context.History.Execute(new MoveTaskCommand(document, task, to));
            moved++;
        }

        return new ToolOutcome($"Moved {moved} object(s) {(parent is null ? "to the top level" : $"into '{parent.Label}'")}.");
    }

    private static IEnumerable<MissionTask> Ancestors(MissionTask task)
    {
        for (MissionTask? at = task.Parent; at is not null; at = at.Parent)
        {
            yield return at;
        }
    }

    /// <summary>Finds a parameter by name, any case, or fails listing the ones there are.</summary>
    /// <param name="task">The object.</param>
    /// <param name="name">The parameter's name.</param>
    /// <returns>The parameter.</returns>
    internal static MissionParameter ParameterOf(MissionTask task, string name) =>
        task.FindParameter(name)
        ?? task.Parameters.Find(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ToolException($"{task.TypeName} has no parameter '{name}'. It has: {string.Join(", ", task.Parameters.Select(static p => p.Name))}.");
}
