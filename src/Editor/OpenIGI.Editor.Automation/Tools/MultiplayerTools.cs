using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Core.Titles;
using OpenIGI.Import.Procedural;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Game.Multiplayer.Modes;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>
/// Multiplayer maps: the layout beside a level that makes it an arena (where the match is played, where each side starts, the points
/// the modes play for, what players carry), spawns laid out for a side, and an analysis of how fair and playable it is.
/// </summary>
internal static class MultiplayerTools
{
    private const string Group = "multiplayer";

    private const string Modes = "Mode ids: tdm (team deathmatch), ffa (free for all), elim (elimination), sd (search and destroy), objective, coop.";

    /// <summary>Gets the tools.</summary>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All()
    {
        JsonObject box = Object(null, ("min", Vector3("Lowest corner, metres."), true), ("max", Vector3("Highest corner, metres."), true));
        JsonObject spawn = Object(
            null,
            ("position", Vector3("Where, metres."), true),
            ("yaw", Number("Which way it faces, degrees, as the layout keeps it."), false),
            ("team", Integer("The side that starts there (0 or 1), or -1 for anyone."), false),
            ("modes", Array("Only for these modes.", String("A mode id.")), false));
        JsonObject point = Object(
            null,
            ("id", String("Its name on the HUD, e.g. A."), true),
            ("kind", String("What it is for.", "capture", "bombsite", "flag", "hostage", "rescue", "buyzone"), true),
            ("position", Vector3("Where, metres."), true),
            ("radius", Number("How near counts as at it, metres (default 4)."), false),
            ("team", Integer("The side it belongs to, or -1."), false));

        yield return new FunctionTool(
            "mp_layout_get",
            Group,
            ToolEffect.Reads,
            "The multiplayer layout of a map (default the open mission), in metres: name, modes, play-area boxes, out-of-bounds seconds, spawns, points, loadout, and whether the level's soldiers and scripts are kept. " + Modes,
            Object(null, ("map", String("The map: a mission id (default the open mission)."), false)),
            Get);

        yield return new FunctionTool(
            "mp_layout_set",
            Group,
            ToolEffect.Edits,
            "Writes a map's multiplayer layout into the project (making the level an arena), as one undoable step. Fields given replace the layout's; 'addSpawns' and 'addPoints' add to it. "
            + "A versus map needs spawns per side (team 0 and 1) or free-for-all spawns (team -1), and the points its modes play for: sd needs bombsites, objective needs capture points. " + Modes,
            Object(
                null,
                ("map", String("The map: a mission id (default the open mission)."), false),
                ("name", String("Its name in the server browser."), false),
                ("modes", Array("The modes it plays.", String("A mode id.")), false),
                ("bounds", Array("Boxes the match is played in; outside them a player is warned and then dies.", box), false),
                ("outOfBoundsSeconds", Number("Seconds out of bounds before dying (default 5)."), false),
                ("spawns", Array("Every spawn (replaces them).", spawn), false),
                ("addSpawns", Array("Spawns to add.", spawn), false),
                ("points", Array("Every point (replaces them).", point), false),
                ("addPoints", Array("Points to add.", point), false),
                ("loadout", Array("What players carry.", Object(null, ("weapon", String("WEAPON_ID_*."), true), ("rounds", Integer("Rounds of ammunition."), false))), false),
                ("keepsSoldiers", Boolean("Keep the level's soldiers in the match."), false),
                ("keepsScripts", Boolean("Keep the level's scripts in the match."), false),
                ("remove", Boolean("Take the project's layout away instead."), false)),
            Set);

        yield return new FunctionTool(
            "mp_spawns_generate",
            Group,
            ToolEffect.Edits,
            "Lays spawns for a side round a base: 'count' places on fairly flat ground within 'radius' of 'around', at least 'spacing' apart, each facing 'faceToward' (default the map's middle). Adds them to the layout as one step.",
            Object(
                null,
                ("map", String("The map (default the open mission)."), false),
                ("team", Integer("The side (0, 1, or -1 for anyone)."), true),
                ("around", Array("The base [x, y] in metres.", Number("metres")), true),
                ("count", Integer("How many (default 8)."), false),
                ("radius", Number("How far out, metres (default 20)."), false),
                ("spacing", Number("Closest two may be, metres (default 4)."), false),
                ("maxSlope", Number("Steepest ground in degrees (default 25)."), false),
                ("faceToward", Array("A point [x, y] they face.", Number("metres")), false),
                ("modes", Array("Only for these modes.", String("A mode id.")), false),
                ("seed", Integer("The seed (default 1)."), false)),
            Generate);

        yield return new FunctionTool(
            "mp_analyze",
            Group,
            ToolEffect.Reads,
            "Checks a map's layout for play: what each mode it lists still lacks, spawns and points outside the bounds or under the ground, each side's distance to every point and to the other side "
            + "(and how even those are), and which enemy spawns can be seen from a spawn over the ground (spawn exposure). Straight-line distances; sight is over the ground and past what the level has standing (models added since the last level_reload count once it is reloaded).",
            Object(null, ("map", String("The map (default the open mission)."), false)),
            Analyze);
    }

    private static string Map(AutomationContext context, ToolArguments arguments) =>
        arguments.OptionalString("map") ?? context.Session.OpenMission?.Id.ToString(CultureInfo.InvariantCulture)
        ?? throw new ToolException("No mission is open; give 'map'.");

    private static string PathOf(AutomationContext context, string map) => $"multiplayer/{context.Session.TitleId}/{map}.json";

    private static MpLayout Read(AutomationContext context, string map)
    {
        if (context.Session.ReadGameFile(PathOf(context, map)) is not { } bytes)
        {
            return new MpLayout { Title = context.Session.TitleId, Map = map };
        }

        return MpLayout.Parse(Encoding.UTF8.GetString(bytes), out string? problem, draft: true)
            ?? throw new ToolException($"The layout of map {map} could not be read: {problem}");
    }

    private static ToolOutcome Get(AutomationContext context, ToolArguments arguments)
    {
        string map = Map(context, arguments);
        bool exists = context.Session.ReadGameFile(PathOf(context, map)) is not null;
        JsonObject json = Json(Read(context, map));
        json["exists"] = exists;
        return new ToolOutcome(exists ? $"The layout of map {map}." : $"Map {map} has no multiplayer layout yet.", json);
    }

    private static double M(double units) => Math.Round(units / WorldUnits.PerMetre, 2);

    private static JsonArray Metres(double[] units) => [.. units.Select(static u => (JsonNode)JsonValue.Create(M(u)))];

    private static double[] Units(Vector3d metres) => [Math.Round(metres.X * WorldUnits.PerMetre), Math.Round(metres.Y * WorldUnits.PerMetre), Math.Round(metres.Z * WorldUnits.PerMetre)];

    private static Vector3d MetresOf(double[] units) => units.Length == 3 ? new Vector3d(units[0], units[1], units[2]) * (1.0 / WorldUnits.PerMetre) : default;

    private static JsonObject Json(MpLayout layout) => new()
    {
        ["map"] = layout.Map,
        ["name"] = layout.Name,
        ["modes"] = new JsonArray([.. layout.Modes.Select(static m => (JsonNode)JsonValue.Create(m)!)]),
        ["bounds"] = new JsonArray([.. layout.Bounds.Select(static b => (JsonNode)new JsonObject { ["min"] = Metres(b.Min), ["max"] = Metres(b.Max) })]),
        ["outOfBoundsSeconds"] = layout.OutOfBoundsSeconds,
        ["spawns"] = new JsonArray([.. layout.Spawns.Select(static s => (JsonNode)new JsonObject
        {
            ["position"] = Metres(s.Position),
            ["yaw"] = s.Yaw,
            ["team"] = s.Team,
            ["modes"] = s.Modes is { } modes ? new JsonArray([.. modes.Select(static m => (JsonNode)JsonValue.Create(m)!)]) : null,
        })]),
        ["points"] = new JsonArray([.. layout.Points.Select(static p => (JsonNode)new JsonObject
        {
            ["id"] = p.Id,
            ["kind"] = p.Kind.ToString().ToLowerInvariant(),
            ["position"] = Metres(p.Position),
            ["radius"] = M(p.Radius),
            ["team"] = p.Team,
        })]),
        ["loadout"] = new JsonArray([.. layout.Loadout.Select(static l => (JsonNode)new JsonObject { ["weapon"] = l.Weapon, ["rounds"] = l.Rounds })]),
        ["keepsSoldiers"] = layout.KeepsSoldiers,
        ["keepsScripts"] = layout.KeepsScripts,
    };

    private static MpSpawn SpawnOf(ToolArguments spec) => new(
        Units(spec.Vector("position")),
        (float)(spec.OptionalNumber("yaw") ?? 0),
        spec.OptionalInteger("team") ?? -1,
        spec.Has("modes") ? [.. spec.Strings("modes")] : null);

    private static MpPoint PointOf(ToolArguments spec) => new(
        spec.String("id"),
        spec.String("kind").ToLowerInvariant() switch
        {
            "capture" => MpPointKind.Capture,
            "bombsite" or "bomb-site" => MpPointKind.BombSite,
            "flag" => MpPointKind.Flag,
            "hostage" => MpPointKind.Hostage,
            "rescue" => MpPointKind.Rescue,
            "buyzone" or "buy-zone" => MpPointKind.BuyZone,
            string other => throw new ToolException($"No point kind '{other}'."),
        },
        Units(spec.Vector("position")),
        Math.Round((spec.OptionalNumber("radius") ?? 4) * WorldUnits.PerMetre),
        spec.OptionalInteger("team") ?? -1);

    private static ToolOutcome Set(AutomationContext context, ToolArguments arguments)
    {
        string map = Map(context, arguments);
        string path = PathOf(context, map);
        if (arguments.Boolean("remove"))
        {
            Write(context, path, null, "Remove Multiplayer Layout");
            return new ToolOutcome($"Took the project's layout of map {map} away.");
        }

        MpLayout layout = Read(context, map);
        layout.Title = context.Session.TitleId;
        layout.Map = map;
        layout.Name = arguments.OptionalString("name") ?? layout.Name;
        if (arguments.Has("modes"))
        {
            layout.Modes = [.. arguments.Strings("modes")];
        }

        if (arguments.Has("bounds"))
        {
            layout.Bounds = [.. arguments.Objects("bounds").Select(static b => new MpBox(Units(b.Vector("min")), Units(b.Vector("max"))))];
        }

        layout.OutOfBoundsSeconds = arguments.OptionalNumber("outOfBoundsSeconds") ?? layout.OutOfBoundsSeconds;
        if (arguments.Has("spawns"))
        {
            layout.Spawns = [.. arguments.Objects("spawns").Select(SpawnOf)];
        }

        layout.Spawns = [.. layout.Spawns, .. arguments.Objects("addSpawns").Select(SpawnOf)];
        if (arguments.Has("points"))
        {
            layout.Points = [.. arguments.Objects("points").Select(PointOf)];
        }

        layout.Points = [.. layout.Points, .. arguments.Objects("addPoints").Select(PointOf)];
        if (arguments.Has("loadout"))
        {
            layout.Loadout = [.. arguments.Objects("loadout").Select(static l => new MpLoadout(l.String("weapon"), l.OptionalInteger("rounds") ?? 0))];
        }

        layout.KeepsSoldiers = arguments.Has("keepsSoldiers") ? arguments.Boolean("keepsSoldiers") : layout.KeepsSoldiers;
        layout.KeepsScripts = arguments.Has("keepsScripts") ? arguments.Boolean("keepsScripts") : layout.KeepsScripts;
        Write(context, path, Encoding.UTF8.GetBytes(layout.ToJson()), "Set Multiplayer Layout");
        return new ToolOutcome($"Wrote the layout of map {map}: {layout.Spawns.Length} spawn(s), {layout.Points.Length} point(s). Check it with mp_analyze.", Json(layout));
    }

    private static void Write(AutomationContext context, string path, byte[]? bytes, string name) =>
        ProjectFiles.Write(context, [(path, bytes)], name);

    private static ToolOutcome Generate(AutomationContext context, ToolArguments arguments)
    {
        string map = Map(context, arguments);
        MpLayout layout = Read(context, map);
        (double cx, double cy) = arguments.OptionalPoint("around") ?? throw new ToolException("'around' is required.");
        int count = Math.Clamp(arguments.OptionalInteger("count") ?? 8, 1, 64);
        double radius = Math.Max(1, arguments.OptionalNumber("radius") ?? 20);
        double spacing = Math.Max(0.5, arguments.OptionalNumber("spacing") ?? 4);
        double maxSlope = arguments.OptionalNumber("maxSlope") ?? 25;
        int seed = arguments.OptionalInteger("seed") ?? 1;
        (double X, double Y) face = arguments.OptionalPoint("faceToward") ?? Middle(layout) ?? (cx, cy + 1);
        int team = arguments.OptionalInteger("team") ?? -1;
        string[]? modes = arguments.Has("modes") ? [.. arguments.Strings("modes")] : null;

        List<Vector3d> placed = [.. layout.Spawns.Select(static s => MetresOf(s.Position))];
        List<MpSpawn> made = [];
        for (int attempt = 0; attempt < count * 60 && made.Count < count; attempt++)
        {
            double angle = Noise.Hash01(attempt, 1, seed) * Math.Tau;
            double reach = radius * Math.Sqrt(Noise.Hash01(attempt, 2, seed));
            double x = cx + (Math.Cos(angle) * reach);
            double y = cy + (Math.Sin(angle) * reach);
            if (context.World.GroundHeight(x, y) is not { } z || Slope(context, x, y, z) > maxSlope
                || placed.Any(p => Math.Sqrt(((p.X - x) * (p.X - x)) + ((p.Y - y) * (p.Y - y))) < spacing))
            {
                continue;
            }

            Vector3d at = new(x, y, z + 0.1);
            placed.Add(at);

            // Heading as the game turns things: 0 faces north (+y), 90 west.
            float yaw = (float)Math.Round(Math.Atan2(-(face.X - x), face.Y - y) * 180 / Math.PI, 1);
            made.Add(new MpSpawn(Units(at), yaw, team, modes));
        }

        if (made.Count == 0)
        {
            throw new ToolException("No spawn could be placed there: no ground, too steep, or too crowded. Widen 'radius' or raise 'maxSlope'.");
        }

        layout.Title = context.Session.TitleId;
        layout.Map = map;
        layout.Spawns = [.. layout.Spawns, .. made];
        Write(context, PathOf(context, map), Encoding.UTF8.GetBytes(layout.ToJson()), "Add Spawns");
        return new ToolOutcome(
            $"Added {made.Count} spawn(s) for team {team}{(made.Count < count ? $" (of {count} asked; the ground allowed no more)" : string.Empty)}.",
            new JsonObject { ["spawns"] = new JsonArray([.. made.Select(static s => (JsonNode)Metres(s.Position))]) });
    }

    private static (double X, double Y)? Middle(MpLayout layout)
    {
        double[][] all = [.. layout.Points.Select(static p => p.Position), .. layout.Spawns.Select(static s => s.Position)];
        return all.Length == 0 ? null : (all.Average(static p => p[0]) / WorldUnits.PerMetre, all.Average(static p => p[1]) / WorldUnits.PerMetre);
    }

    private static double Slope(AutomationContext context, double x, double y, double z) =>
        context.World.GroundHeight(x + 1, y) is { } east && context.World.GroundHeight(x, y + 1) is { } north
            ? Math.Atan(Math.Sqrt(((east - z) * (east - z)) + ((north - z) * (north - z)))) * 180 / Math.PI
            : 0;

    private static ToolOutcome Analyze(AutomationContext context, ToolArguments arguments)
    {
        string map = Map(context, arguments);
        MpLayout layout = Read(context, map);
        List<string> problems = [];
        string[] modes = layout.Modes.Length > 0 ? layout.Modes : [MatchModes.TeamDeathmatch, MatchModes.FreeForAll];
        foreach (string mode in modes)
        {
            MpLayout played = layout.ForMode(mode);
            bool teams = MatchModes.IsVersus(mode) && MatchModes.HasTeams(mode);
            if (teams && (!played.SpawnsFor(0).Any() || !played.SpawnsFor(1).Any() || played.Spawns.All(static s => s.Team < 0)))
            {
                problems.Add($"{mode}: needs spawns for team 0 and team 1.");
            }

            if (!teams && played.Spawns.Length < 4 && mode != MatchModes.Coop)
            {
                problems.Add($"{mode}: has {played.Spawns.Length} spawn(s); free for all wants at least one per player (8 or more).");
            }

            if (mode == MatchModes.SearchAndDestroy && !played.Points.Any(static p => p.Kind == MpPointKind.BombSite))
            {
                problems.Add("sd: needs at least one bombsite point (two is usual, A and B).");
            }

            if (mode == MatchModes.Objective && !played.Points.Any(static p => p.Kind == MpPointKind.Capture))
            {
                problems.Add("objective: needs capture points.");
            }
        }

        if (layout.Bounds.Length == 0)
        {
            problems.Add("No bounds: players can wander the whole level. Add boxes round the arena.");
        }

        foreach ((string what, double[] at) in layout.Spawns.Select((s, i) => ($"spawn {i}", s.Position)).Concat(layout.Points.Select(static p => ($"point {p.Id}", p.Position))))
        {
            Vector3d m = MetresOf(at);
            if (!layout.InBounds(m * WorldUnits.PerMetre))
            {
                problems.Add($"{what} at [{m.X:0.#}, {m.Y:0.#}, {m.Z:0.#}] is outside the bounds.");
            }

            if (context.World.GroundHeight(m.X, m.Y) is { } ground && m.Z < ground - 0.3)
            {
                problems.Add($"{what} at [{m.X:0.#}, {m.Y:0.#}] is {ground - m.Z:0.#} m under the ground.");
            }
        }

        JsonObject sides = [];
        Vector3d[][] bySide = [[.. layout.Spawns.Where(static s => s.Team == 0).Select(static s => MetresOf(s.Position))], [.. layout.Spawns.Where(static s => s.Team == 1).Select(static s => MetresOf(s.Position))]];
        for (int team = 0; team < 2; team++)
        {
            Vector3d[] own = bySide[team];
            Vector3d[] enemy = bySide[1 - team];
            if (own.Length == 0)
            {
                continue;
            }

            Vector3d centre = Centroid(own);
            JsonObject toPoints = [];
            foreach (MpPoint p in layout.Points)
            {
                toPoints[p.Id] = Math.Round(Distance2(centre, MetresOf(p.Position)), 1);
            }

            int seen = 0;
            foreach (Vector3d from in own)
            {
                seen += enemy.Count(to => Sees(context, from, to));
            }

            sides[team.ToString(CultureInfo.InvariantCulture)] = new JsonObject
            {
                ["spawns"] = own.Length,
                ["centre"] = ObjectJson.Metres(centre),
                ["toEnemy"] = enemy.Length > 0 ? Math.Round(Distance2(centre, Centroid(enemy)), 1) : null,
                ["nearestEnemySpawn"] = enemy.Length > 0 ? Math.Round(own.Min(a => enemy.Min(b => Distance2(a, b))), 1) : null,
                ["toPoints"] = toPoints,
                ["enemySpawnsInSight"] = seen,
            };
            if (seen > 0)
            {
                problems.Add($"Team {team}'s spawns see {seen} enemy spawn(s) over open ground: players can be shot as they appear. Screen them with cover or move them apart.");
            }

            if (enemy.Length > 0 && own.Min(a => enemy.Min(b => Distance2(a, b))) < 25)
            {
                problems.Add($"Team {team} has a spawn within 25 m of an enemy spawn.");
            }
        }

        // How even the sides' runs to each point are: a point much nearer one side favours it.
        JsonObject fairness = [];
        if (bySide[0].Length > 0 && bySide[1].Length > 0)
        {
            foreach (MpPoint p in layout.Points.Where(static p => p.Team < 0))
            {
                double a = Distance2(Centroid(bySide[0]), MetresOf(p.Position));
                double b = Distance2(Centroid(bySide[1]), MetresOf(p.Position));
                double ratio = Math.Round(Math.Min(a, b) / Math.Max(Math.Max(a, b), 1e-6), 2);
                fairness[p.Id] = ratio;
                if (ratio < 0.7 && layout.Modes.All(static m => m != MatchModes.SearchAndDestroy))
                {
                    problems.Add($"Point {p.Id} is much nearer team {(a < b ? 0 : 1)} ({Math.Min(a, b):0} m against {Math.Max(a, b):0} m).");
                }
            }
        }

        return new ToolOutcome(
            problems.Count == 0 ? $"Map {map} looks ready to play." : $"Map {map}: {problems.Count} thing(s) to look at.",
            new JsonObject
            {
                ["problems"] = new JsonArray([.. problems.Select(static p => (JsonNode)JsonValue.Create(p)!)]),
                ["sides"] = sides,
                ["pointFairness"] = fairness,
            });
    }

    private static Vector3d Centroid(Vector3d[] points) =>
        new(points.Average(static p => p.X), points.Average(static p => p.Y), points.Average(static p => p.Z));

    private static double Distance2(Vector3d a, Vector3d b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    // Whether a standing player's eyes at one place see another's: over the ground (sampled every metre) and past what the
    // level has standing (walls, buildings, cover), when the host can say.
    private static bool Sees(AutomationContext context, Vector3d from, Vector3d to)
    {
        Vector3d a = from + new Vector3d(0, 0, 1.6);
        Vector3d b = to + new Vector3d(0, 0, 1.6);
        double length = Distance2(a, b);
        if (length > 250 || context.World.Blocked(a, b) == true)
        {
            return false;
        }

        int steps = Math.Max(2, (int)length);
        for (int i = 1; i < steps; i++)
        {
            double t = i / (double)steps;
            Vector3d at = a + ((b - a) * t);
            if (context.World.GroundHeight(at.X, at.Y) is { } ground && ground > at.Z)
            {
                return false;
            }
        }

        return true;
    }
}
