using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Automation;
using OpenIGI.Editor.Automation.Tools;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Editor.Viewport;
using OpenIGI.Game.Ai;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor;

/// <summary>Automation's guards: placing them with their kit, their patrols, their orders, and the AI graph they walk.</summary>
internal sealed partial class EditorSession
{
    private const string GuardGroup = "guards";

    private IEnumerable<AutomationTool> GuardTools()
    {
        JsonObject waypoint = Object(
            null,
            ("at", Array("Where [x, y] (or [x, y, z]) in metres; stood on the ground.", Number("metres")), true),
            ("run", Boolean("Run there rather than walk."), false),
            ("wait", Number("Seconds to wait there."), false),
            ("crouch", Boolean("Crouch there until the next waypoint."), false),
            ("lookAt", Array("A point [x, y] to turn and look at there.", Number("metres")), false),
            ("animation", Integer("A predefined animation number to play there."), false));

        yield return new FunctionTool(
            "guards_list",
            GuardGroup,
            ToolEffect.Reads,
            "The mission's soldiers: ref, label, where, model, team, AI type, guns, the AI graph they walk, their patrol's waypoints, and their orders (alarm, view, gunner).",
            Object(null),
            (c, _) => GuardsList(c));

        if (!_host.Authoring.CanBuildGuardPatrols)
        {
            yield break;
        }

        yield return new FunctionTool(
            "guard_add",
            GuardGroup,
            ToolEffect.Edits,
            "Adds soldiers (IGI1), each standing on the ground on the AI graph there (one is built when there is none), with kit and, optionally, a patrol and orders. "
            + "Model defaults to the level's own soldiers'; aiType is an AITYPE_* name (default AITYPE_GUARD_AK); weapons are WEAPON_ID_* names. Team 1 is the enemy. "
            + "A guard with no patrol stands guard where it is placed, facing 'heading' degrees (0 north, 90 west).",
            Object(
                null,
                ("guards", Array("The soldiers.", Object(
                    null,
                    ("position", Array("Where [x, y] in metres.", Number("metres")), true),
                    ("label", String("Its label (default Guard)."), false),
                    ("heading", Number("Which way it faces, degrees."), false),
                    ("model", String("Its model."), false),
                    ("team", Integer("Its team (default 1)."), false),
                    ("aiType", String("AITYPE_* (default AITYPE_GUARD_AK)."), false),
                    ("weapons", Array("WEAPON_ID_* names (default AK47 and a grenade).", String("A weapon.")), false),
                    ("patrol", Array("Waypoints, in order.", waypoint), false),
                    ("stop", Boolean("End the patrol at its last waypoint rather than going round again."), false),
                    ("orders", Any("Orders, as guard_orders takes them."), false))), true)),
            (c, a) => GuardAdd(c, a));

        yield return new FunctionTool(
            "guard_patrol",
            GuardGroup,
            ToolEffect.Edits,
            "Lays a soldier's patrol through waypoints (replacing the one it had), each on the AI graph's node there or a new one; it goes round again unless stop=true. An empty list takes the patrol away.",
            Object(
                null,
                ("guard", ObjectRef("The soldier."), true),
                ("waypoints", Array("Waypoints, in order.", waypoint), true),
                ("stop", Boolean("End at the last waypoint."), false)),
            (c, a) => GuardPatrol(c, a));

        yield return new FunctionTool(
            "guard_orders",
            GuardGroup,
            ToolEffect.Edits,
            "Sets what a soldier's AI script says (IGI1): viewLength metres and viewGamma degrees it sees, invulnerable, the alarm control it runs to and the alarm trigger it sets off (object refs), "
            + "alarmAccess before|after (raise the alarm before fighting or after), gunner (a mounted gun it mans), alarmPatrol (another soldier's or its own patrol path ref it walks once the alarm sounds). Give 'none' to clear one.",
            Object(
                null,
                ("guard", ObjectRef("The soldier."), true),
                ("viewLength", Number("Metres it sees."), false),
                ("viewGamma", Number("Degrees wide it sees."), false),
                ("invulnerable", Boolean("Cannot be hurt."), false),
                ("alarmControl", String("Alarm control object ref, or none."), false),
                ("alarmTrigger", String("Alarm trigger object ref, or none."), false),
                ("alarmAccess", String("When it raises the alarm.", "before", "after"), false),
                ("gunner", String("Mounted gun object ref, or none."), false),
                ("alarmPatrol", String("PatrolPath object ref, or none."), false)),
            (c, a) => GuardOrdersSet(c, a, a.Json));

        yield return new FunctionTool(
            "nav_build",
            GuardGroup,
            ToolEffect.Edits,
            "Builds an AI navigation graph over the walkable ground in a square round a point (IGI1), for soldiers to walk; written when the mission is saved.",
            Object(
                null,
                ("center", Array("The middle [x, y] in metres.", Number("metres")), true),
                ("side", Number("The square's side in metres (default 200)."), false),
                ("maxNodes", Integer("At most so many nodes (default 256)."), false)),
            (c, a) => NavBuild(c, a));
    }

    private void RequireGuardEditing()
    {
        if (!_host.Authoring.CanBuildGuardPatrols)
        {
            throw new ToolException("Guards, patrols and AI graphs are made in I.G.I. 1 missions here.");
        }
    }

    private ToolOutcome GuardsList(AutomationContext context)
    {
        MissionDocument document = context.Document;
        JsonArray list = [];
        foreach (MissionTask soldier in document.EnumerateTasks().Where(PatrolTool.IsSoldier))
        {
            MissionTask? ai = PatrolPaths.Ai(soldier);
            JsonObject json = ObjectJson.Brief(context, soldier);
            json["model"] = GuardKit.ModelOf(soldier);
            json["team"] = soldier.FindParameter("Team") is { } team && team.TryGetNumbers(out double[] t) && t.Length > 0 ? t[0] : null;
            json["aiType"] = ai?.FindParameter("AI Type") is { Arguments.Count: > 0 } type && ScriptValues.TryGetString(type.Arguments[0], out string name) ? name : null;
            json["graph"] = ai?.FindParameter("Graph ID") is { } graph && graph.TryGetNumbers(out double[] g) && g.Length > 0 ? $"#{g[0]}" : null;
            json["weapons"] = new JsonArray([.. soldier.Children.Where(static c => c.TypeName == "Gun")
                .Select(static gun => gun.Parameters.FirstOrDefault() is { Arguments.Count: > 0 } p && ScriptValues.TryGetString(p.Arguments[0], out string w) ? (JsonNode)JsonValue.Create(w)! : null)]);
            if (PatrolPaths.Path(soldier) is { } path)
            {
                PatrolRoute route = PatrolRoute.Read(path);
                json["patrol"] = new JsonObject { ["path"] = context.RefOf(path), ["waypoints"] = route.Waypoints.Count, ["stops"] = route.Stops };
            }

            if (_host.Authoring.CanBuildGuardPatrols && ai is { Id: >= 0 })
            {
                AiGuardOrders orders = _guards.Of(soldier);
                json["orders"] = new JsonObject
                {
                    ["viewLength"] = orders.ViewLength,
                    ["viewGamma"] = orders.ViewGamma,
                    ["invulnerable"] = orders.IsInvulnerable,
                    ["alarmControl"] = orders.AlarmControlId is { } control ? $"#{control}" : null,
                    ["alarmTrigger"] = orders.AlarmTriggerId is { } trigger ? $"#{trigger}" : null,
                    ["alarmAccess"] = orders.AlarmAccess?.ToString(),
                    ["gunner"] = orders.GunnerId is { } gun ? $"#{gun}" : null,
                    ["alarmPatrol"] = orders.AlarmPatrolPathId is { } alarm ? $"#{alarm}" : null,
                };
            }

            list.Add((JsonNode)json);
        }

        return new ToolOutcome($"{list.Count} soldier(s).", new JsonObject { ["soldiers"] = list });
    }

    private ToolOutcome GuardAdd(AutomationContext context, ToolArguments arguments)
    {
        RequireGuardEditing();
        MissionDocument document = context.Document;
        Game.World.IEditableTerrain terrain = _host.Terrain ?? throw new ToolException("No level is up to stand guards on.");
        JsonArray made = [];
        foreach (ToolArguments spec in arguments.Objects("guards"))
        {
            (double x, double y) = spec.OptionalPoint("position") ?? throw new ToolException("A guard needs a 'position' [x, y].");
            GuardKit kit = new(
                spec.OptionalString("label") ?? "Guard",
                spec.OptionalString("model"),
                spec.OptionalInteger("team") ?? 1,
                spec.OptionalString("aiType") ?? GuardKit.Default.AiType,
                spec.Has("weapons") ? spec.Strings("weapons") : GuardKit.Default.Weapons,
                spec.OptionalNumber("heading") is { } heading ? heading * Math.PI / 180 : null);
            (MissionTask? soldier, string? problem) = PlaceGuard(document, terrain, new Vector3d(x, y, 0), kit);
            if (soldier is null)
            {
                throw new ToolException(problem ?? "No guard could be added.");
            }

            if (kit.Model is { } model && _host.HasModel(model) == false)
            {
                throw new ToolException($"This level has no model '{model}'; models_find lists them.");
            }

            if (spec.Has("patrol"))
            {
                LayPatrol(context, soldier, spec.Json["patrol"], spec.Boolean("stop"));
            }

            if (spec.Json["orders"] is JsonObject orders)
            {
                GuardOrdersSet(context, new ToolArguments(orders), orders, soldier);
            }

            made.Add((JsonNode)ObjectJson.Brief(context, soldier));
        }

        return new ToolOutcome($"Added {made.Count} soldier(s).", new JsonObject { ["soldiers"] = made });
    }

    private ToolOutcome GuardPatrol(AutomationContext context, ToolArguments arguments)
    {
        RequireGuardEditing();
        MissionTask soldier = Soldier(context, arguments.String("guard"));
        int count = LayPatrol(context, soldier, arguments.Json["waypoints"], arguments.Boolean("stop"));
        return new ToolOutcome($"Laid a patrol of {count} waypoint(s) for {context.RefOf(soldier)}.");
    }

    private static MissionTask Soldier(AutomationContext context, string reference)
    {
        MissionTask soldier = context.Resolve(reference);
        return PatrolTool.IsSoldier(soldier) ? soldier : throw new ToolException($"{context.RefOf(soldier)} is not a soldier (a HumanSoldier with HumanAI).");
    }

    // The soldier's patrol laid through the waypoints; how many it has.
    private int LayPatrol(AutomationContext context, MissionTask soldier, JsonNode? waypoints, bool stop)
    {
        if (_viewport.Patrol is not { } tool)
        {
            throw new ToolException("Patrols cannot be laid here.");
        }

        List<PatrolPlace> places = [];
        if (waypoints is JsonArray list)
        {
            int i = 0;
            foreach (JsonNode? item in list)
            {
                if (item is not JsonObject json)
                {
                    throw new ToolException($"Waypoint {i} is not an object.");
                }

                ToolArguments spec = new(json);
                double[] at = ToolArguments.Numbers(json["at"], $"waypoints[{i++}].at");
                List<PatrolPlaceAction> actions = [];
                if (spec.OptionalPoint("lookAt") is { } look)
                {
                    actions.Add(new PatrolPlaceAction(new PatrolAction(PatrolPause.LookAt), new Vector3d(look.X, look.Y, 0)));
                }

                if (spec.Boolean("crouch"))
                {
                    actions.Add(new PatrolPlaceAction(new PatrolAction(PatrolPause.Crouch)));
                }

                if (spec.OptionalInteger("animation") is { } animation)
                {
                    actions.Add(new PatrolPlaceAction(new PatrolAction(PatrolPause.Animation, animation)));
                }

                if (spec.OptionalNumber("wait") is { } wait)
                {
                    actions.Add(new PatrolPlaceAction(new PatrolAction(PatrolPause.Wait, Math.Max(0, wait))));
                }

                places.Add(new PatrolPlace(new Vector3d(at[0], at.Length > 1 ? at[1] : 0, at.Length > 2 ? at[2] : 0), spec.Boolean("run"), actions));
            }
        }

        MissionTask? before = tool.Soldier;
        try
        {
            if (!tool.Begin(soldier) || !tool.Lay(places, stop, "Patrol"))
            {
                throw new ToolException($"{context.RefOf(soldier)} has no AI graph to walk, and none could be built where it stands.");
            }
        }
        finally
        {
            if (before is null || !tool.Begin(before))
            {
                tool.End();
            }
        }

        return places.Count;
    }

    private ToolOutcome GuardOrdersSet(AutomationContext context, ToolArguments arguments, JsonObject json, MissionTask? soldier = null)
    {
        RequireGuardEditing();
        soldier ??= Soldier(context, arguments.String("guard"));
        AiGuardOrders orders = _guards.Of(soldier);
        int? IdOrNone(string name, int? now)
        {
            if (arguments.OptionalString(name) is not { } text)
            {
                return now;
            }

            if (text.Equals("none", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            MissionTask task = context.Resolve(text);
            return task.Id > 0 ? task.Id : throw new ToolException($"{context.RefOf(task)} has no script id; give it one (objects_set id).");
        }

        orders = orders with
        {
            ViewLength = arguments.OptionalNumber("viewLength") is { } length ? (float)length : orders.ViewLength,
            ViewGamma = arguments.OptionalNumber("viewGamma") is { } gamma ? (float)gamma : orders.ViewGamma,
            IsInvulnerable = json.ContainsKey("invulnerable") ? arguments.Boolean("invulnerable") : orders.IsInvulnerable,
            AlarmControlId = IdOrNone("alarmControl", orders.AlarmControlId),
            AlarmTriggerId = IdOrNone("alarmTrigger", orders.AlarmTriggerId),
            GunnerId = IdOrNone("gunner", orders.GunnerId),
            AlarmPatrolPathId = IdOrNone("alarmPatrol", orders.AlarmPatrolPathId),
            AlarmAccess = arguments.OptionalString("alarmAccess") switch
            {
                null => orders.AlarmAccess,
                "before" => AiAlarmAccess.BeforeCombat,
                "after" => AiAlarmAccess.AfterCombat,
                string other => throw new ToolException($"alarmAccess is before or after, not '{other}'."),
            },
        };
        ApplyOrRefuse(_guards.Set(soldier, orders, out string? refusal), refusal, context);
        return new ToolOutcome($"Set the orders of {context.RefOf(soldier)}.");
    }

    private static void ApplyOrRefuse(Core.Commands.IEditorCommand? step, string? refusal, AutomationContext context)
    {
        if (refusal is not null)
        {
            throw new ToolException(refusal);
        }

        if (step is not null)
        {
            context.History.Execute(step);
        }
    }

    private ToolOutcome NavBuild(AutomationContext context, ToolArguments arguments)
    {
        RequireGuardEditing();
        MissionDocument document = context.Document;
        (double x, double y) = arguments.OptionalPoint("center") ?? throw new ToolException("'center' is required.");
        if (_workspace.Mission is not { } mission || _host.Terrain is not { } terrain)
        {
            throw new ToolException("No level is up to build a graph over.");
        }

        double z = terrain.TryGetHeight(x, y, out double h) ? h : 0;
        NavGraphRequest request = new(new Vector3d(x, y, z), Math.Clamp(arguments.OptionalNumber("side") ?? 200, 20, 2000), Math.Clamp(arguments.OptionalInteger("maxNodes") ?? 256, 8, 4096));
        NavGraphBuilt built = AddNavGraph(document, mission, terrain, request)
            ?? throw new ToolException("No AI graph could be built there: the mission does not declare AIGraph, has no free task id, or there is no walkable ground.");
        return new ToolOutcome(
            $"Built AI graph {context.RefOf(built.Task)}: {built.Nodes} nodes, {built.Links} links. Soldiers walk it with HumanAI \"Graph ID\" {built.Task.Id}.",
            new JsonObject { ["graph"] = context.RefOf(built.Task), ["nodes"] = built.Nodes, ["links"] = built.Links });
    }
}
