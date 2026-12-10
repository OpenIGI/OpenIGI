using System.Reflection;
using OpenIGI.Mcp;

namespace OpenIGI.Editor.Automation;

/// <summary>
/// The design knowledge offered with the tools: guides to read (resources) and ways of working to follow (prompts), for single-player
/// missions, multiplayer maps and cutscenes.
/// </summary>
public sealed class DesignLibrary : IMcpResourceSource, IMcpPromptSource
{
    private const string Scheme = "openigi://guide/";

    private static readonly (string Name, string Title, string Description)[] Guides =
    [
        ("conventions", "Conventions", "Units, headings, how objects are named, undo, and how to check work. Read first."),
        ("single-player", "Single-player missions", "Objectives, acts, routes, guard density and patrols, alarms, logic and a polish checklist."),
        ("multiplayer", "Multiplayer maps", "Lanes, choke points, sizes, spawns, bombsites and capture points, fairness."),
        ("cutscenes", "Cutscenes", "Shot grammar, the 180 and 30 degree rules, moves, lenses, a typical intro, and the workflow."),
    ];

    private static readonly McpPrompt[] Prompts =
    [
        new("design-sp-mission", "Design and build a complete single-player mission from a brief.", [new("brief", "What the mission is: place, goal, mood.", Required: true), new("mission", "A mission id to build on (default a new mission).")]),
        new("design-mp-map", "Design and build a multiplayer map for given modes.", [new("brief", "The map: setting, size, modes.", Required: true), new("mission", "The level to lay it out on.")]),
        new("direct-cutscene", "Direct a cutscene in the open mission.", [new("brief", "What it shows and why.", Required: true)]),
        new("polish-pass", "Review the open mission and fix what would make it feel unfinished.", []),
    ];

    /// <inheritdoc/>
    public IReadOnlyList<McpResource> ListResources() =>
        [.. Guides.Select(static g => new McpResource(Scheme + g.Name, g.Title, g.Description))];

    /// <inheritdoc/>
    public Task<McpResourceText> ReadResourceAsync(string uri, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(uri);
        string name = uri.StartsWith(Scheme, StringComparison.Ordinal) ? uri[Scheme.Length..] : uri;
        return Guides.Any(g => g.Name == name)
            ? Task.FromResult(new McpResourceText(Scheme + name, Read(name)))
            : throw new McpException(McpException.InvalidParams, $"No guide '{uri}'.");
    }

    /// <inheritdoc/>
    public IReadOnlyList<McpPrompt> ListPrompts() => Prompts;

    /// <summary>Gets a guide's text.</summary>
    /// <param name="name">Its name: conventions, single-player, multiplayer or cutscenes.</param>
    /// <returns>The text.</returns>
    public static string Guide(string name) => Read(name);

    /// <inheritdoc/>
    public (string Description, string Message) GetPrompt(string name, IReadOnlyDictionary<string, string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        string brief = arguments.GetValueOrDefault("brief", string.Empty);
        string on = arguments.TryGetValue("mission", out string? mission) && mission.Length > 0 ? $"Work in mission {mission} (mission_open)." : "Start a new mission (mission_create, blank: true) unless one is open that fits.";
        return name switch
        {
            "design-sp-mission" => ("Design and build a single-player mission.", $"""
                Build this single-player mission: {brief}

                {on} Read openigi://guide/conventions and openigi://guide/single-player first. Then work in passes, checking each before the next:
                1. Plan: editor_status, view_overhead; decide objectives, routes, the compound(s), the start and the exit. Say the plan in a few lines.
                2. Ground: terrain_info; shape it (terrain_shape plateaus for compounds, hills, ramps) and paint paths.
                3. Blockout: models_find for buildings, walls, fences, towers, cover; objects_create them (onGround), level_reload, view_overhead and view_render to check.
                4. Guards: nav_build over each compound; guard_add with patrols and alarm orders; guards_list to check.
                5. Logic: objectives and messages as rules (rule_set), the exit unlocked by the last objective; rules_check.
                6. Intro: cutscene_compose an establishing sequence with playAtStart; cutscene_preview and fix.
                7. Verify: mission_validate and mission_fix; mission_save; play_start, play_control "god on" and "speed 4", play_wait, play_status; play_stop. Fix what you find and repeat.
                Finish with a short summary of what was built and what to try.
                """),
            "design-mp-map" => ("Design and build a multiplayer map.", $"""
                Build this multiplayer map: {brief}

                {on} Read openigi://guide/conventions and openigi://guide/multiplayer first. Then:
                1. Plan lanes, choke points, the two bases and the mode points on view_overhead; say the plan.
                2. Shape the ground and place cover and buildings (terrain_*, objects_create onGround); level_reload and look.
                3. mp_layout_set: name, modes, tight bounds, points (bombsites / capture points), loadout.
                4. mp_spawns_generate for team 0 and team 1 at the bases, facing the middle; ffa spawns spread out if ffa is played.
                5. mp_analyze until it reports no problems; view_render each base and site to check cover.
                6. mission_save. Summarise the map and how each mode plays on it.
                """),
            "direct-cutscene" => ("Direct a cutscene.", $"""
                Direct this cutscene in the open mission: {brief}

                Read openigi://guide/cutscenes first. Find the subjects (objects_find) and give them script ids if they lack them; level_reload.
                Write a shot list (size, angle, side, move, seconds) that follows the grammar, then cutscene_compose it (with 'line' when two subjects face each other).
                cutscene_preview it, judge each frame (framing, horizon, nothing blocking the lens, continuity), and revise with cutscene_shot_set or compose again with replace.
                Hook it up: playAtStart for an intro, or a rule / run condition for a mid-mission scene. Save.
                """),
            "polish-pass" => ("Polish the open mission.", """
                Review the open mission as a player and a designer would, then fix it. Read openigi://guide/single-player (or multiplayer) for the checklist.
                Look: view_overhead, mission_validate, rules_list, guards_list, cutscene_list (and mp_analyze for a map).
                Look for: unreachable or unmarked objectives, guards in walls or without patrols where they should walk, patrols in step, missing messages, no intro, no exit, floating or buried objects, empty stretches without cover.
                Fix each with the tools, checking as you go; play_start for a quick run at speed 4 with god on; then save and list what changed.
                """),
            _ => throw new McpException(McpException.InvalidParams, $"No prompt '{name}'."),
        };
    }

    private static string Read(string name)
    {
        using Stream stream = typeof(DesignLibrary).Assembly.GetManifestResourceStream($"OpenIGI.Editor.Automation.Guides.{name}.md")
            ?? throw new McpException(McpException.InternalError, $"The guide '{name}' is missing from the build.");
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }
}
