using System.Globalization;
using System.Text.Json.Nodes;
using OpenIGI.Editor.Automation;
using OpenIGI.Editor.Automation.Tools;
using OpenIGI.Editor.Core.Rules;
using OpenIGI.Game.Ai;
using OpenIGI.Host.DevTools;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor;

/// <summary>Automation's play-tests: the open mission played, watched and steered, so what is made can be tried.</summary>
internal sealed partial class EditorSession
{
    private const string PlayGroup = "playtest";

    private readonly List<SoldierSnapshot> _automationSoldiers = [];

    private IEnumerable<AutomationTool> PlayTools()
    {
        yield return new FunctionTool(
            "play_start",
            PlayGroup,
            ToolEffect.Acts,
            "Saves the mission and plays it from its start, as the editor's Play does, waiting until it is up. Then steer it with play_control, let it run with play_wait, and read it with play_status; play_stop returns to editing.",
            Object(null),
            PlayStartAsync);

        if (_host.Authoring.CanSolveMission)
        {
            yield return new FunctionTool(
                "mission_solve",
                PlayGroup,
                ToolEffect.Acts,
                "Proves the mission can be completed: plays it (starting a play-test if none is running) with a solver that works back from the "
                + "level's own Complete logic -- stands in areas, picks up, uses switches and terminals, takes out named targets, escorts -- "
                + "with god mode on and the play-test sped up. Returns whether it completed, failed or ran out of time, what it was working on, "
                + "and the tail of its log. A mission that cannot be completed shows where its logic is stuck. IGI1.",
                Object(
                    null,
                    ("seconds", Number("The most real seconds to let it play (default 300, at most 600)."), false),
                    ("speed", Number("Play-test speed while it plays (default 4)."), false),
                    ("god", Boolean("God mode while it plays (default true)."), false)),
                SolveAsync);
        }

        yield return new FunctionTool(
            "play_stop",
            PlayGroup,
            ToolEffect.Acts,
            "Stops the play-test and returns to editing.",
            Object(null),
            (_, _) =>
            {
                RequirePlaying();
                StopPlaying();
                return new ToolOutcome("Back to editing.");
            });

        yield return new FunctionTool(
            "play_control",
            PlayGroup,
            ToolEffect.Acts,
            "Steers the play-test: pause, run, step [frames], speed <x> (e.g. 4 to fast-forward), god on|off (the player cannot be hurt), unseen on|off (guards do not see the player), camera (free camera).",
            Object(null, ("command", String("The command, e.g. \"speed 4\"."), true)),
            (_, a) =>
            {
                RequirePlaying();
                return new ToolOutcome(_host.PlaytestCommand(a.String("command")));
            });

        yield return new FunctionTool(
            "play_wait",
            PlayGroup,
            ToolEffect.Acts,
            "Lets the play-test run for some seconds of real time (at most 120; raise the speed to see more of the game), or until a rule runs; then says what happened, as play_status does.",
            Object(
                null,
                ("seconds", Number("Seconds of real time (default 10)."), false),
                ("untilRule", String("Stop waiting once this rule (its id) has run."), false)),
            PlayWaitAsync);

        yield return new FunctionTool(
            "play_status",
            PlayGroup,
            ToolEffect.Reads,
            "The play-test as it stands: paused, speed, god and unseen; seconds played; which rules have run and when; and every soldier: where, alive, health, alerted, whether it sees its target, and what its mind is doing.",
            Object(null),
            (_, _) => new ToolOutcome(_host.Playtest.Paused ? "Paused." : "Playing.", PlayStatus()));

        yield return new FunctionTool(
            "play_entities",
            PlayGroup,
            ToolEffect.Reads,
            "Things in the running level (soldiers, objects, the player), each with an id play_teleport takes, its kind, name, where it is and its state. 'filter' narrows by kind or name.",
            Object(null, ("filter", String("Kind or name to match."), false)),
            (_, a) =>
            {
                RequirePlaying();
                List<InspectableEntity> found = [];
                _host.Inspector.Describe(a.OptionalString("filter") ?? string.Empty, found);
                JsonArray list = [.. found.Take(200).Select(static e => (JsonNode)new JsonObject
                {
                    ["id"] = e.Id,
                    ["kind"] = e.Kind,
                    ["name"] = e.Name,
                    ["position"] = ObjectJson.Metres(e.Position),
                    ["state"] = e.State,
                })];
                return new ToolOutcome($"{list.Count} thing(s).", new JsonObject { ["entities"] = list });
            });

        yield return new FunctionTool(
            "play_teleport",
            PlayGroup,
            ToolEffect.Acts,
            "Moves the player to a thing in the running level (an id from play_entities), to try a part of the mission without walking there.",
            Object(null, ("entity", Integer("The thing's id."), true)),
            (_, a) =>
            {
                RequirePlaying();
                return _host.Inspector.TryTeleportPlayerTo(a.OptionalInteger("entity") ?? -1)
                    ? new ToolOutcome("Moved the player.")
                    : throw new ToolException("No such thing to move the player to.");
            });
    }

    private async Task<ToolOutcome> SolveAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        if (!IsPlaying)
        {
            await PlayStartAsync(context, arguments, cancellation).ConfigureAwait(true);
        }

        if ((!arguments.Has("god") || arguments.Boolean("god")) && !_host.Playtest.God)
        {
            _host.PlaytestCommand("god");
        }

        _host.PlaytestCommand(string.Create(CultureInfo.InvariantCulture, $"speed {arguments.OptionalNumber("speed") ?? 4}"));
        string started = _host.StartSolve();
        if (_host.Solve is null)
        {
            throw new ToolException(started);
        }

        DateTime until = DateTime.UtcNow.AddSeconds(Math.Clamp(arguments.OptionalNumber("seconds") ?? 300, 5, 600));
        while (DateTime.UtcNow < until && IsPlaying && _host.Solve is { Outcome: null })
        {
            await Task.Delay(100, cancellation).ConfigureAwait(true);
        }

        Host.Editor.EditorSolve solve = _host.Solve!;
        if (solve.Outcome is null)
        {
            _host.StopSolve();
        }

        string[] log = solve.Log.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        string verdict = solve.Outcome switch
        {
            true => "The mission can be completed: the solver finished it.",
            false => "The mission failed while the solver played it; read the log for what it was doing.",
            null => IsPlaying ? $"Not finished in the time given; it was working on: {solve.Goal}." : "The play-test ended before the mission did.",
        };
        return new ToolOutcome(verdict, new JsonObject
        {
            ["completed"] = solve.Outcome,
            ["goal"] = solve.Goal,
            ["seconds"] = Math.Round(_logicWatch.PlaySeconds, 1),
            ["log"] = new JsonArray([.. log.TakeLast(80).Select(static l => (JsonNode)JsonValue.Create(l.TrimEnd())!)]),
        });
    }

    private void RequirePlaying()
    {
        if (!IsPlaying)
        {
            throw new ToolException("The mission is not being played; start with play_start.");
        }
    }

    private async Task<ToolOutcome> PlayStartAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        if (IsPlaying)
        {
            return new ToolOutcome("Already playing.", PlayStatus());
        }

        _ = context.Document;
        Play();
        if (!IsPlaying)
        {
            throw new ToolException("The mission could not be played (it could not be saved, or none is open).");
        }

        DateTime until = DateTime.UtcNow.AddMinutes(3);
        await Task.Delay(500, cancellation).ConfigureAwait(true);
        while (_host.IsWarmingUp || _host.Mission is null)
        {
            if (DateTime.UtcNow > until)
            {
                throw new ToolException("The mission did not come up within three minutes.");
            }

            await Task.Delay(100, cancellation).ConfigureAwait(true);
        }

        return new ToolOutcome("Playing.", PlayStatus());
    }

    private async Task<ToolOutcome> PlayWaitAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        RequirePlaying();
        double seconds = Math.Clamp(arguments.OptionalNumber("seconds") ?? 10, 0.1, 120);
        string? rule = arguments.OptionalString("untilRule");
        DateTime until = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < until && IsPlaying && (rule is null || !_logicWatch.RulesRun.ContainsKey(rule)))
        {
            await Task.Delay(50, cancellation).ConfigureAwait(true);
        }

        if (!IsPlaying)
        {
            return new ToolOutcome("The play-test ended while waiting.");
        }

        return new ToolOutcome(rule is not null && _logicWatch.RulesRun.ContainsKey(rule) ? $"The rule {rule} ran." : "Waited.", PlayStatus());
    }

    private JsonObject PlayStatus()
    {
        RequirePlaying();
        Host.Editor.EditorPlaytest state = _host.Playtest;
        IReadOnlyList<Rule> rules = RuleBook.Read(_workspace.Logic.Layout.Actions);
        JsonArray ran = [.. rules.Where(r => _logicWatch.RulesRun.ContainsKey(r.Id)).Select(r => (JsonNode)new JsonObject
        {
            ["id"] = r.Id,
            ["name"] = r.Name,
            ["at"] = Math.Round(_logicWatch.RulesRun[r.Id], 1),
        })];
        JsonArray waiting = [.. rules.Where(r => r.IsEnabled && !_logicWatch.RulesRun.ContainsKey(r.Id)).Select(static r => (JsonNode)JsonValue.Create(r.Id)!)];
        _host.SnapshotSoldiers(_automationSoldiers);
        JsonArray soldiers = [.. _automationSoldiers.Where(static s => !s.IsCutsceneActor).Select(static s => (JsonNode)new JsonObject
        {
            ["name"] = s.Name,
            ["position"] = ObjectJson.Metres(s.Position),
            ["dead"] = s.IsDead,
            ["health"] = Math.Round(s.HealthFraction, 2),
            ["alerted"] = s.HasMind ? s.Alerted : null,
            ["seesTarget"] = s.HasMind ? s.SeesTarget : null,
            ["doing"] = s.HasMind ? s.Doing : null,
        })];
        return new JsonObject
        {
            ["paused"] = state.Paused,
            ["speed"] = state.Speed,
            ["god"] = state.God,
            ["unseen"] = state.Unseen,
            ["seconds"] = Math.Round(_logicWatch.PlaySeconds, 1),
            ["rulesRun"] = ran,
            ["rulesWaiting"] = waiting,
            ["soldiers"] = soldiers,
        };
    }

}
