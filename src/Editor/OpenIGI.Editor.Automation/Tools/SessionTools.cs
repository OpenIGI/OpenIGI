using System.Text.Json.Nodes;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>The editor itself: what is open, opening and making missions, saving, and moving through the history.</summary>
public static class SessionTools
{
    private const string Group = "session";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        yield return new FunctionTool(
            "editor_status",
            Group,
            ToolEffect.Reads,
            "What the editor has open: the title (igi1/igi2), the mission and how many objects it has, whether it is loading, unsaved changes, what is selected, and the project folder. Call this first.",
            Object(null),
            Status);

        yield return new FunctionTool(
            "mission_list",
            Group,
            ToolEffect.Reads,
            "Every mission of the running title in campaign order, with its id, name, folder and (I.G.I. 2) game mode: SNGL single-player or MULT multiplayer.",
            Object(null),
            static (c, _) =>
            {
                JsonArray missions = [.. c.Session.Missions.Select(static m => (JsonNode)new JsonObject
                {
                    ["id"] = m.Id,
                    ["name"] = m.Name,
                    ["directory"] = m.Directory,
                    ["mode"] = m.GameMode,
                })];
                return new ToolOutcome($"{missions.Count} missions.", new JsonObject { ["missions"] = missions });
            });

        yield return new FunctionTool(
            "mission_open",
            Group,
            ToolEffect.Acts,
            "Opens a mission in the editor and waits until it has loaded. Unsaved changes to the open mission are lost: call mission_save first.",
            Object(null, ("missionId", Integer("The mission's id from mission_list."), true)),
            OpenAsync);

        yield return new FunctionTool(
            "mission_create",
            Group,
            ToolEffect.Acts,
            "Makes a new mission under a new id, copied from an existing one (its ground, sky, light and everything placed), and opens it. With blank=true it keeps only the ground and the player, ready to build on: "
            + "ground 'keep' (the level's own), 'flat', or 'seeded' (rolling hills from 'seed'). openIgiOnly=true lets it use what OpenIGI adds (it will not load in the original game). The original mission is never changed.",
            Object(
                null,
                ("fromMissionId", Integer("The mission to start from."), true),
                ("name", String("The new mission's name, 31 characters at most."), true),
                ("blank", Boolean("Start from bare ground with only the player (default false: keep everything)."), false),
                ("ground", String("For a blank mission: the ground (default keep).", "keep", "flat", "seeded"), false),
                ("seed", Integer("For seeded ground: the seed (default 1)."), false),
                ("openIgiOnly", Boolean("Target OpenIGI rather than the original game (default false)."), false),
                ("joinCampaign", Boolean("Make the campaign go on to it after its last mission (default false)."), false)),
            CreateAsync);

        yield return new FunctionTool(
            "mission_save",
            Group,
            ToolEffect.Acts,
            "Saves the open mission into the project (objects, logic, scripts and changed ground). The game's own files are never overwritten.",
            Object(null),
            static (c, _) => c.Session.Save()
                ? new ToolOutcome($"Saved {c.Session.OpenMission?.Name} into the project.")
                : throw new ToolException("No mission is open."));

        yield return new FunctionTool(
            "level_reload",
            Group,
            ToolEffect.Acts,
            "Saves the open mission and loads its level again, then waits until it is up. New and changed objects are in the mission at once, but the running world (renders, play, the ground under new buildings) shows them only after this. Call it before view_render or play tools when you have built things.",
            Object(null),
            ReloadAsync);

        yield return new FunctionTool(
            "history",
            Group,
            ToolEffect.Reads,
            "The open mission's edit history, newest last, and what undo and redo would do next.",
            Object(null, ("last", Integer("How many recent entries to list (default 30)."), false)),
            static (c, a) =>
            {
                int last = a.OptionalInteger("last") ?? 30;
                return new ToolOutcome(
                    $"{c.History.Done.Count} steps done, {c.History.Undone.Count} undone.",
                    new JsonObject
                    {
                        ["done"] = new JsonArray([.. c.History.Done.TakeLast(last).Select(static d => (JsonNode)d.Name)]),
                        ["undo"] = c.History.UndoName,
                        ["redo"] = c.History.RedoName,
                        ["unsaved"] = c.History.IsDirty,
                    });
            });

        yield return new FunctionTool(
            "undo",
            Group,
            ToolEffect.Acts,
            "Undoes the last steps of the history (each automation call is one step).",
            Object(null, ("steps", Integer("How many steps (default 1)."), false)),
            static (c, a) => Step(c, a.OptionalInteger("steps") ?? 1, undo: true));

        yield return new FunctionTool(
            "redo",
            Group,
            ToolEffect.Acts,
            "Redoes steps that were undone.",
            Object(null, ("steps", Integer("How many steps (default 1)."), false)),
            static (c, a) => Step(c, a.OptionalInteger("steps") ?? 1, undo: false));
    }

    private static ToolOutcome Status(AutomationContext context, ToolArguments arguments)
    {
        IAutomationSession session = context.Session;
        JsonObject json = new()
        {
            ["title"] = session.TitleId,
            ["loading"] = session.IsLoading,
            ["project"] = session.ProjectDirectory,
        };
        if (session.OpenMission is { } mission)
        {
            json["mission"] = new JsonObject { ["id"] = mission.Id, ["name"] = mission.Name, ["directory"] = mission.Directory, ["mode"] = mission.GameMode };
        }

        if (session.Document is { } document)
        {
            json["objects"] = document.EnumerateTasks().Count();
            json["declaredTypes"] = document.Declarations.Count;
            json["unsaved"] = session.History.IsDirty;
            json["selection"] = new JsonArray([.. session.Selection.Take(20).Select(t => (JsonNode)ObjectJson.Brief(context, t))]);
        }

        if (session.LoadError is { } error)
        {
            json["loadError"] = error;
        }

        string said = session.OpenMission is { } open
            ? session.IsLoading ? $"Loading {open.Name}." : $"{open.Name} (mission {open.Id}) is open."
            : "No mission is open.";
        return new ToolOutcome(said, json);
    }

    private static async Task<ToolOutcome> OpenAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        int id = arguments.OptionalInteger("missionId") ?? throw new ToolException("'missionId' is required.");
        if (!context.Session.RequestOpen(id))
        {
            throw new ToolException($"The title has no mission {id}; see mission_list.");
        }

        await WaitForMissionAsync(context, id, cancellation).ConfigureAwait(true);
        return Status(context, arguments);
    }

    private static async Task<ToolOutcome> ReloadAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        AutomationMission mission = context.Session.OpenMission ?? throw new ToolException("No mission is open.");
        if (!context.Session.ReloadLevel())
        {
            throw new ToolException("The mission could not be saved, so the level was not reloaded; see editor_status.");
        }

        // The reload starts at the next frame boundary: let it begin before waiting for it to finish.
        await Task.Delay(250, cancellation).ConfigureAwait(true);
        await WaitForMissionAsync(context, mission.Id, cancellation).ConfigureAwait(true);
        ToolOutcome status = Status(context, arguments);
        return status with { Summary = $"Saved and reloaded the level. {status.Summary}" };
    }

    private static async Task<ToolOutcome> CreateAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        (int? id, string? problem) = context.Session.CreateMission(new MissionCreation(
            arguments.OptionalInteger("fromMissionId") ?? throw new ToolException("'fromMissionId' is required."),
            arguments.String("name"),
            arguments.Boolean("blank"),
            arguments.OptionalString("ground") ?? "keep",
            arguments.OptionalInteger("seed") ?? 1,
            arguments.Boolean("openIgiOnly"),
            arguments.Boolean("joinCampaign")));
        if (id is not { } made)
        {
            throw new ToolException(problem ?? "The mission could not be made.");
        }

        await WaitForMissionAsync(context, made, cancellation).ConfigureAwait(true);
        ToolOutcome status = Status(context, arguments);
        return status with { Summary = $"Made mission {made} and opened it. {status.Summary}" };
    }

    // Loading takes frames; the editor thread keeps drawing while this waits.
    private static async Task WaitForMissionAsync(AutomationContext context, int id, CancellationToken cancellation)
    {
        DateTime giveUp = DateTime.UtcNow.AddMinutes(3);
        while (context.Session.IsLoading || context.Session.OpenMission?.Id != id || (context.Session.Document is null && context.Session.LoadError is null))
        {
            if (DateTime.UtcNow > giveUp)
            {
                throw new ToolException($"Mission {id} did not finish loading in three minutes; call editor_status to see where it is.");
            }

            await Task.Delay(100, cancellation).ConfigureAwait(true);
        }
    }

    private static ToolOutcome Step(AutomationContext context, int steps, bool undo)
    {
        int done = 0;
        while (done < steps && (undo ? context.History.Undo() : context.History.Redo()))
        {
            done++;
        }

        return new ToolOutcome(
            $"{(undo ? "Undid" : "Redid")} {done} step(s).",
            new JsonObject { ["undo"] = context.History.UndoName, ["redo"] = context.History.RedoName });
    }
}
