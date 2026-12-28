using System.Globalization;
using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Cutscenes;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Game.World;
using OpenIGI.Mcp;
using OpenIGI.Scripting.Qsc;
using static OpenIGI.Editor.Automation.ToolSchema;

namespace OpenIGI.Editor.Automation.Tools;

/// <summary>
/// Cutscenes: scenes, their shots (camera keys), rigs, whole sequences composed from a shot list with the framing worked out, and
/// pictures of a scene at moments of it so it can be seen and revised.
/// </summary>
internal static class CutsceneTools
{
    private const string Group = "cutscenes";

    /// <summary>Gets the tools.</summary>
    /// <param name="canCueSound">Whether a conditional sound can follow the scene clock.</param>
    /// <returns>The tools.</returns>
    public static IEnumerable<AutomationTool> All(bool canCueSound)
    {
        yield return new FunctionTool(
            "cutscene_list",
            Group,
            ToolEffect.Reads,
            "The mission's cutscenes: each scene's ref, id, length, whether it plays at the mission's start, and its shots (camera keys) with when each starts, how long it holds, where the camera is, what it looks at, the lens in degrees, and whether it glides into the next key or cuts. Also the cues timed on the scene's clock and what it animates.",
            Object(null, ("scene", ObjectRef("Only this scene (default all)."), false)),
            List);

        yield return new FunctionTool(
            "cutscene_create",
            Group,
            ToolEffect.Edits,
            "Makes a new, empty cutscene (letterbox and fades like the level's own scenes). Add shots with cutscene_compose, cutscene_shot_add or cutscene_rig. "
            + "playAtStart makes it the mission's intro; otherwise trigger it from logic by making its Run condition true (cutscene_set run).",
            Object(
                null,
                ("name", String("Its label."), true),
                ("playAtStart", Boolean("Play it once as the mission starts."), false)),
            Create);

        yield return new FunctionTool(
            "cutscene_set",
            Group,
            ToolEffect.Edits,
            "Changes a scene: playAtStart, its Run condition (a script expression; the scene plays while it holds, e.g. \"Objective_12.isCompleted\"), or its time scale.",
            Object(
                null,
                ("scene", ObjectRef("The scene."), true),
                ("playAtStart", Boolean("Make it the mission's intro."), false),
                ("run", String("Its Run condition, as script text."), false),
                ("timeScale", Number("How fast its clock runs (1 is real time)."), false)),
            Set);

        yield return new FunctionTool(
            "cutscene_shot_add",
            Group,
            ToolEffect.Edits,
            "Adds a camera key to a scene: the camera at 'eye' looking at 'lookAt' (or at the object 'look'), holding 'seconds'. "
            + "With glide=true the camera flies on into the next key over those seconds (a move); false holds still then cuts. 'watch' keeps it turned to an object as it moves; 'ride' carries it with one.",
            Object(
                null,
                ("scene", ObjectRef("The scene."), true),
                ("eye", Vector3("Where the camera is, in metres."), true),
                ("lookAt", Vector3("What it looks at, in metres."), false),
                ("look", ObjectRef("Or: the object it looks at."), false),
                ("seconds", Number("How long until the next key (default 3)."), false),
                ("glide", Boolean("Fly on into the next key (default false: hold, then cut)."), false),
                ("fov", Number("Horizontal field of view in degrees (default 60)."), false),
                ("watch", ObjectRef("An object it stays turned to."), false),
                ("ride", ObjectRef("An object it is carried by."), false),
                ("after", ObjectRef("The key it follows (default the scene's end)."), false),
                ("label", String("Its label (default \"Shot\")."), false)),
            ShotAdd);

        yield return new FunctionTool(
            "cutscene_shot_set",
            Group,
            ToolEffect.Edits,
            "Changes a camera key: where it is and looks, how long, glide or cut, lens, watch or ride (\"none\" to stop), and easing into the next key (none, in, out, inout, even).",
            Object(
                null,
                ("shot", ObjectRef("The key."), true),
                ("eye", Vector3("Where the camera is."), false),
                ("lookAt", Vector3("What it looks at."), false),
                ("look", ObjectRef("Or: the object it looks at."), false),
                ("seconds", Number("How long until the next key."), false),
                ("glide", Boolean("Fly on into the next key."), false),
                ("fov", Number("Horizontal field of view in degrees."), false),
                ("watch", String("An object ref, or \"none\"."), false),
                ("ride", String("An object ref, or \"none\"."), false),
                ("ease", String("Easing into the next key.", "none", "in", "out", "inout", "even"), false)),
            ShotSet);

        yield return new FunctionTool(
            "cutscene_rig",
            Group,
            ToolEffect.Edits,
            "Adds a camera rig to a scene as one move: 'rail' runs along 'points' (on the ground, 'height' above it) watching 'subject' if given; 'crane' swings an arm of 'radius' round the subject rising 'height' over 'sweep' degrees; 'orbit' circles the subject at 'radius' and 'height'.",
            Object(
                null,
                ("scene", ObjectRef("The scene."), true),
                ("kind", String("The rig.", "rail", "crane", "orbit"), true),
                ("subject", ObjectRef("What it watches or goes round."), false),
                ("points", Array("For rail: points [x, y] in metres.", Array("A point.", Number("metres"))), false),
                ("seconds", Number("How long it runs (default 6)."), false),
                ("radius", Number("Crane reach or orbit distance, metres (default 12)."), false),
                ("height", Number("Rail height, crane rise, orbit height, metres (default 4)."), false),
                ("sweep", Number("Degrees a crane or orbit swings (default 90)."), false),
                ("heading", Number("Where a crane or orbit starts, degrees from +X (default 0)."), false),
                ("after", ObjectRef("The key it follows (default the scene's end)."), false)),
            Rig);

        yield return new FunctionTool(
            "cutscene_compose",
            Group,
            ToolEffect.Edits,
            "Builds a whole sequence from a shot list, the way a director calls it, framing each shot from its subject's size and facing: "
            + "size extreme-wide | wide | full | medium | close | extreme-close; angle eye | high | low | overhead; side front | three-quarter-left | left | back | right | three-quarter-right (relative to where the subject faces); "
            + "move static | push-in | pull-out | orbit-left | orbit-right | crane-up | crane-down | truck-left | truck-right | flyover; ease for moves; seconds per shot. "
            + "Give 'line' (two objects) to keep every shot on one side of the line of action (the 180-degree rule): shots on the far side are mirrored. "
            + "Cameras are kept above the ground. Makes a new scene with 'name', or adds to 'scene' (replace=true clears its keys first). Check it with cutscene_preview.",
            Object(
                null,
                ("scene", ObjectRef("An existing scene to add to."), false),
                ("name", String("Or: the label of a new scene."), false),
                ("playAtStart", Boolean("For a new scene: play it as the mission starts."), false),
                ("replace", Boolean("Clear the scene's keys first."), false),
                ("line", Array("Two object refs: the line of action.", ObjectRef()), false),
                ("shots", Array("The shots, in order.", Object(
                    null,
                    ("subject", ObjectRef("What the shot is of."), false),
                    ("point", Vector3("Or: a point in metres it is of."), false),
                    ("subjectHeight", Number("The subject's height in metres, when its model does not say (default 1.8, a person)."), false),
                    ("size", String("Shot size (default medium).", "extreme-wide", "wide", "full", "medium", "close", "extreme-close"), false),
                    ("angle", String("Camera height (default eye).", "eye", "high", "low", "overhead"), false),
                    ("side", String("Where the camera stands (default three-quarter-left).", "front", "three-quarter-left", "left", "back", "right", "three-quarter-right"), false),
                    ("move", String("Camera move (default static).", "static", "push-in", "pull-out", "orbit-left", "orbit-right", "crane-up", "crane-down", "truck-left", "truck-right", "flyover"), false),
                    ("ease", String("Easing of a move (default inout).", "none", "in", "out", "inout", "even"), false),
                    ("seconds", Number("Length (default 3)."), false),
                    ("fov", Number("Horizontal field of view in degrees (default 60)."), false),
                    ("watch", Boolean("Keep the camera turned to the subject as it moves (default true for moves of a subject object)."), false))), true)),
            Compose);

        if (canCueSound)
        {
            yield return new FunctionTool(
                "cutscene_cue_sound",
                Group,
                ToolEffect.Edits,
                "Cues a sound on a scene's clock (I.G.I. 1), as the shipped intros do: a ConditionalSound that plays from 'from' seconds of the scene until "
                + "'until' (default: until the scene stops), named for a sound definition (sounds_list; sound_import brings a WAV in). "
                + "Heard as the camera hears it unless 'position' or 'at' places it in the world. cutscene_list shows it among the scene's cues.",
                Object(
                    null,
                    ("scene", ObjectRef("The scene."), true),
                    ("sound", String("The sound definition's name."), true),
                    ("from", Number("Scene seconds it starts at (default 0)."), false),
                    ("until", Number("Scene seconds it stops at (default: when the scene stops)."), false),
                    ("position", Vector3("Where it sounds from, in metres (default: with the camera)."), false),
                    ("at", ObjectRef("Or an object it sounds from."), false),
                    ("label", String("Its label (default the sound's name)."), false)),
                CueSound);
        }

        yield return new FunctionTool(
            "cutscene_preview",
            Group,
            ToolEffect.Acts,
            "Pictures of a scene as its camera sees it at moments of it (default: the middle of each key's span, at most 12), to check framing and continuity. Needs the editor with a window.",
            Object(
                null,
                ("scene", ObjectRef("The scene."), true),
                ("times", Array("Moments in scene seconds.", Number("seconds")), false),
                ("width", Integer("Picture width (default 480)."), false),
                ("height", Integer("Picture height (default 270)."), false)),
            PreviewAsync);
    }

    // The type a scene's sounds are, and what its parameters are called.
    private const string SoundType = "ConditionalSound";

    private static ToolOutcome CueSound(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask scene = Scene(context, arguments.String("scene"));
        if (!document.Declarations.ContainsKey(SoundType))
        {
            throw new ToolException("This level declares no ConditionalSound; in I.G.I. 2 a scene's sound is a SoundGenerator's, played by its script (SoundGenerator_PlaySound).");
        }

        if (scene.Id < 0)
        {
            throw new ToolException($"{context.RefOf(scene)} has no script id for a cue to read its clock by.");
        }

        string sound = arguments.String("sound");
        if (!SoundTools.Defines(context, sound))
        {
            throw new ToolException($"No sound definition is named '{sound}'; find one with sounds_list, or bring a WAV in with sound_import.");
        }

        double from = Math.Max(0, arguments.OptionalNumber("from") ?? 0);
        double? until = arguments.OptionalNumber("until");
        if (until is { } end && end <= from)
        {
            throw new ToolException("'until' comes after 'from'.");
        }

        // The scene's clock, as the shipped levels read it: its tick against seconds times the game's frequency, held to while
        // it runs (its clock stays at its end once it has stopped).
        string clock = string.Create(CultureInfo.InvariantCulture, $"CutScene_{scene.Id}");
        List<string> terms = [$"{clock}.isRun"];
        if (from > 0)
        {
            terms.Add(string.Create(CultureInfo.InvariantCulture, $"{clock}.nTick > {from:0.###}*GAME_FREQUENCY"));
        }

        if (until is { } stop)
        {
            terms.Add(string.Create(CultureInfo.InvariantCulture, $"{clock}.nTick < {stop:0.###}*GAME_FREQUENCY"));
        }

        Vector3d? where = arguments.OptionalString("at") is { } at
            ? TaskPlacement.PositionMetres(context.Resolve(at)) ?? throw new ToolException($"{at} has no position to sound from.")
            : arguments.OptionalVector("position");
        int id = MissionIds.Free(MissionIds.Used(document)) ?? throw new ToolException("Every script id is in use.");
        MissionTask cue = new(SoundType, arguments.OptionalString("label") ?? sound, id);
        document.ApplyDeclaration(cue);
        MissionTask? parent = scene.Parent;
        context.History.Execute(new InsertTaskCommand(document, cue, new TaskLocation(parent, parent is null ? document.RootTasks.Count() : parent.Children.Count)));
        context.History.Execute(new SetParameterCommand(document, cue, "Condition", [new Scripting.Qsc.QscStringLiteral(string.Join(" && ", terms))]));
        context.History.Execute(new SetParameterCommand(document, cue, "SoundDef", [new Scripting.Qsc.QscStringLiteral(sound)]));
        Vector3d units = (where ?? default) * WorldUnits.PerMetre;
        context.History.Execute(SetParameterCommand.Numbers(document, cue, "Position", [units.X, units.Y, units.Z]));
        context.History.Execute(new SetParameterCommand(document, cue, "Relative to microphone", [ScriptValues.Bool(where is null)]));
        return new ToolOutcome(
            string.Create(CultureInfo.InvariantCulture, $"Cued '{sound}' in {context.RefOf(scene)} from {from:0.##} s{(until is { } u ? string.Create(CultureInfo.InvariantCulture, $" to {u:0.##} s") : " until it stops")}, as {context.RefOf(cue)}."),
            new JsonObject { ["cue"] = context.RefOf(cue), ["condition"] = string.Join(" && ", terms) });
    }

    private static MissionTask Scene(AutomationContext context, string reference)
    {
        MissionTask scene = context.Resolve(reference);
        return scene.TypeName == CutsceneModel.SceneType ? scene : throw new ToolException($"{context.RefOf(scene)} is a {scene.TypeName}, not a cutscene.");
    }

    private static ToolOutcome List(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        IReadOnlyList<MissionTask> scenes = arguments.OptionalString("scene") is { } one ? [Scene(context, one)] : CutsceneModel.Scenes(document);
        JsonArray list = [.. scenes.Select(s => (JsonNode)SceneJson(context, document, s))];
        return new ToolOutcome($"{list.Count} cutscene(s).", new JsonObject { ["scenes"] = list });
    }

    private static JsonObject SceneJson(AutomationContext context, MissionDocument document, MissionTask scene)
    {
        JsonArray shots = [.. CutsceneModel.Shots(scene).Select(shot =>
        {
            MissionTask camera = shot.Camera;
            CutsceneKey key = CutsceneMoves.KeyOf(camera);
            Vector3d eye = key.Position * (1.0 / WorldUnits.PerMetre);
            Matrix3f turn = Matrix3f.FromEngineEulerAngles(key.Alpha, key.Beta, key.Gamma);
            JsonObject json = new()
            {
                ["ref"] = context.RefOf(camera),
                ["label"] = camera.Label,
                ["start"] = Math.Round(shot.Start, 2),
                ["seconds"] = Math.Round(shot.Length, 2),
                ["eye"] = ObjectJson.Metres(eye),
                ["looks"] = ObjectJson.Metres(new Vector3d(turn.M13, turn.M23, turn.M33)),
                ["fov"] = Math.Round(CameraLens.DegreesOf(key.FieldOfView), 1),
                ["glide"] = key.SmoothToNext,
            };
            if (Id(camera, "Target task ID") is > 0 and int watch)
            {
                json["watch"] = $"#{watch}";
            }

            if (Id(camera, "Link task ID") is > 0 and int ride)
            {
                json["ride"] = $"#{ride}";
            }

            if (CutsceneEasing.Of(scene, camera) is not CutsceneEase.None and CutsceneEase ease)
            {
                json["ease"] = ease.ToString().ToLowerInvariant();
            }

            return (JsonNode)json;
        })];
        JsonArray cues = [.. CutsceneModel.Cues(document, scene).Select(c => (JsonNode)new JsonObject
        {
            ["ref"] = context.RefOf(c.Task),
            ["label"] = c.Task.Label,
            ["parameter"] = c.Parameter,
            ["at"] = Math.Round(c.Seconds, 2),
        })];
        JsonArray animations = [.. CutsceneModel.Animations(document, scene).Select(a => (JsonNode)new JsonObject
        {
            ["ref"] = context.RefOf(a.Task),
            ["start"] = Math.Round(a.Start, 2),
            ["seconds"] = Math.Round(a.Length, 2),
            ["target"] = a.TargetId > 0 ? $"#{a.TargetId}" : null,
        })];
        return new JsonObject
        {
            ["ref"] = context.RefOf(scene),
            ["label"] = scene.Label,
            ["id"] = scene.Id,
            ["seconds"] = Math.Round(CutsceneModel.Length(scene), 2),
            ["timeScale"] = CutsceneModel.TimeScale(scene),
            ["run"] = scene.FindParameter("Run") is { Arguments: [Scripting.Qsc.QscStringLiteral { Value: var run }] } ? run : null,
            ["playsAtStart"] = PlaysAtStart(scene),
            ["shots"] = shots,
            ["cues"] = cues,
            ["animations"] = animations,
        };
    }

    private static int Id(MissionTask camera, string parameter) =>
        camera.FindParameter(parameter) is { } found && found.TryGetNumbers(out double[] v) && v.Length > 0 ? (int)v[0] : -1;

    private static ToolOutcome Create(AutomationContext context, ToolArguments arguments)
    {
        MissionTask scene = NewScene(context, arguments.String("name"), arguments.Boolean("playAtStart"));
        return new ToolOutcome($"Made the cutscene {context.RefOf(scene)}.", new JsonObject { ["scene"] = context.RefOf(scene) });
    }

    private static MissionTask NewScene(AutomationContext context, string name, bool playAtStart)
    {
        MissionDocument document = context.Document;
        int id = MissionIds.Free(MissionIds.Used(document)) ?? throw new ToolException("Every script id is in use.");
        (IEditorCommand step, MissionTask scene) = CutsceneModel.AddScene(document, name, id)
            ?? throw new ToolException("This level declares no cutscenes (no CutScene task type), so none can be made in it.");
        context.History.Execute(step);
        if (playAtStart)
        {
            context.History.Execute(CutsceneModel.PlayAtStart(document, scene));
        }

        return scene;
    }

    private static ToolOutcome Set(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask scene = Scene(context, arguments.String("scene"));
        if (arguments.Boolean("playAtStart"))
        {
            context.History.Execute(CutsceneModel.PlayAtStart(document, scene));
        }

        if (arguments.OptionalString("run") is { } run)
        {
            context.History.Execute(new SetParameterCommand(document, scene, "Run", [new Scripting.Qsc.QscStringLiteral(run)]));
        }

        if (arguments.OptionalNumber("timeScale") is { } scale)
        {
            context.History.Execute(SetParameterCommand.Numbers(document, scene, CutsceneModel.TimeScaleParameter, [Math.Max(0.01, scale)]));
        }

        return new ToolOutcome($"Changed {context.RefOf(scene)}.", SceneJson(context, document, scene));
    }

    private static ToolOutcome ShotAdd(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask scene = Scene(context, arguments.String("scene"));
        Vector3d eye = arguments.Vector("eye");
        Vector3d look = LookTarget(context, arguments) ?? throw new ToolException("Give 'lookAt' or 'look'.");
        MissionTask camera = AddKey(
            context,
            scene,
            context.ResolveOptional(arguments.OptionalString("after")),
            eye,
            look,
            arguments.OptionalNumber("seconds") ?? 3,
            arguments.Boolean("glide"),
            arguments.OptionalNumber("fov") ?? 60);
        if (arguments.OptionalString("label") is { } label)
        {
            camera.Label = label;
        }

        if (context.ResolveOptional(arguments.OptionalString("watch")) is { } watch)
        {
            context.History.Execute(CutsceneModel.Watch(document, camera, IdOf(context, watch)));
        }

        if (context.ResolveOptional(arguments.OptionalString("ride")) is { } ride)
        {
            context.History.Execute(CutsceneModel.Ride(document, camera, IdOf(context, ride)));
        }

        return new ToolOutcome($"Added the key {context.RefOf(camera)}.", new JsonObject { ["shot"] = context.RefOf(camera) });
    }

    private static Vector3d? LookTarget(AutomationContext context, ToolArguments arguments) =>
        arguments.OptionalVector("lookAt")
        ?? (context.ResolveOptional(arguments.OptionalString("look")) is { } task ? SubjectOf(context, task, null).Aim(0.85) : null);

    private static int IdOf(AutomationContext context, MissionTask task) =>
        task.Id > 0 ? task.Id : throw new ToolException($"{context.RefOf(task)} has no script id, so a camera cannot name it; give it one (objects_set id).");

    // A key added to the history: the camera where it is given, turned to what it looks at.
    private static MissionTask AddKey(AutomationContext context, MissionTask scene, MissionTask? after, Vector3d eye, Vector3d look, double seconds, bool glide, double fovDegrees)
    {
        MissionDocument document = context.Document;
        Vector3f turn = CutsceneCameraMath.LookAt(eye * WorldUnits.PerMetre, look * WorldUnits.PerMetre).ToEngineEulerAngles();
        Vector3d units = eye * WorldUnits.PerMetre;
        (IEditorCommand step, MissionTask camera) = CutsceneModel.AddShot(document, scene, after, (units.X, units.Y, units.Z), (turn.X, turn.Y, turn.Z), Math.Max(0, seconds))
            ?? throw new ToolException("This level declares no cutscene cameras (no EditCamera task type).");
        camera.FindParameter("FOV")?.SetNumbers([Math.Round(CameraLens.TangentOf(fovDegrees), 4)]);
        camera.FindParameter("Smooth to next")?.SetNumbers([glide ? 1 : 0]);
        context.History.Execute(step);
        return camera;
    }

    private static ToolOutcome ShotSet(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask camera = context.Resolve(arguments.String("shot"));
        if (camera.TypeName != CutsceneModel.CameraType)
        {
            throw new ToolException($"{context.RefOf(camera)} is not a cutscene camera key.");
        }

        MissionTask scene = SceneOf(camera) ?? throw new ToolException($"{context.RefOf(camera)} is not in a cutscene.");
        CutsceneKey key = CutsceneMoves.KeyOf(camera);
        Vector3d eye = arguments.OptionalVector("eye") ?? key.Position * (1.0 / WorldUnits.PerMetre);
        if (arguments.Has("eye") || arguments.Has("lookAt") || arguments.Has("look"))
        {
            Matrix3f now = Matrix3f.FromEngineEulerAngles(key.Alpha, key.Beta, key.Gamma);
            Vector3d look = LookTarget(context, arguments) ?? (eye + new Vector3d(now.M13, now.M23, now.M33));
            Vector3f turn = CutsceneCameraMath.LookAt(eye * WorldUnits.PerMetre, look * WorldUnits.PerMetre).ToEngineEulerAngles();
            Vector3d units = eye * WorldUnits.PerMetre;
            context.History.Execute(CutsceneModel.SetView(document, camera, (units.X, units.Y, units.Z), (turn.X, turn.Y, turn.Z)));
        }

        if (arguments.OptionalNumber("seconds") is { } seconds)
        {
            context.History.Execute(CutsceneModel.SetLength(document, scene, camera, seconds));
        }

        if (arguments.Has("glide"))
        {
            context.History.Execute(CutsceneModel.SetSmooth(document, camera, arguments.Boolean("glide")));
        }

        if (arguments.OptionalNumber("fov") is { } fov)
        {
            context.History.Execute(SetParameterCommand.Numbers(document, camera, "FOV", [Math.Round(CameraLens.TangentOf(fov), 4)]));
        }

        if (arguments.OptionalString("watch") is { } watch)
        {
            context.History.Execute(CutsceneModel.Watch(document, camera, IsNone(watch) ? -1 : IdOf(context, context.Resolve(watch))));
        }

        if (arguments.OptionalString("ride") is { } ride)
        {
            context.History.Execute(CutsceneModel.Ride(document, camera, IsNone(ride) ? -1 : IdOf(context, context.Resolve(ride))));
        }

        if (arguments.OptionalString("ease") is { } ease)
        {
            Ease(context, scene, camera, ease);
        }

        return new ToolOutcome($"Changed the key {context.RefOf(camera)}.");
    }

    private static bool IsNone(string text) => text.Equals("none", StringComparison.OrdinalIgnoreCase) || text == "-1";

    private static MissionTask? SceneOf(MissionTask task)
    {
        for (MissionTask? at = task.Parent; at is not null; at = at.Parent)
        {
            if (at.TypeName == CutsceneModel.SceneType)
            {
                return at;
            }
        }

        return null;
    }

    private static void Ease(AutomationContext context, MissionTask scene, MissionTask key, string name)
    {
        CutsceneEase ease = name.ToLowerInvariant() switch
        {
            "none" => CutsceneEase.None,
            "in" => CutsceneEase.In,
            "out" => CutsceneEase.Out,
            "inout" or "in-out" => CutsceneEase.InOut,
            "even" => CutsceneEase.Even,
            _ => throw new ToolException($"No ease '{name}'."),
        };
        if (CutsceneEasing.Set(context.Document, scene, key, ease) is { } step)
        {
            context.History.Execute(step);
        }
    }

    private static ToolOutcome Rig(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask scene = Scene(context, arguments.String("scene"));
        CutsceneRigKind kind = arguments.String("kind").ToLowerInvariant() switch
        {
            "rail" => CutsceneRigKind.Rail,
            "crane" => CutsceneRigKind.Crane,
            "orbit" => CutsceneRigKind.Orbit,
            string other => throw new ToolException($"No rig '{other}'."),
        };
        MissionTask? subject = context.ResolveOptional(arguments.OptionalString("subject"));
        Vector3d? centre = subject is null ? null : TaskPlacement.PositionMetres(subject);
        if (kind != CutsceneRigKind.Rail && centre is null)
        {
            throw new ToolException("A crane or orbit needs a 'subject' with a position.");
        }

        List<Vector3d> points = [.. arguments.Points("points").Select(p => new Vector3d(p.X, p.Y, context.World.GroundHeight(p.X, p.Y) ?? 0))];
        CutsceneRig rig = new(
            CutsceneRigs.NewName(scene, kind),
            kind,
            scene.Id,
            subject is { Id: > 0 } s ? s.Id : -1,
            points,
            arguments.OptionalNumber("seconds") ?? 6,
            arguments.OptionalNumber("radius") ?? 12,
            arguments.OptionalNumber("height") ?? 4,
            arguments.OptionalNumber("sweep") ?? 90,
            arguments.OptionalNumber("heading") ?? 0,
            string.Empty);
        (IEditorCommand step, CutsceneRig placed) = CutsceneRigs.Place(document, scene, rig, centre, context.ResolveOptional(arguments.OptionalString("after")))
            ?? throw new ToolException("The rig makes no keys: a rail needs two points or more, a crane or orbit a subject.");
        context.History.Execute(step);
        return new ToolOutcome($"Added {placed.Name} ({CutsceneRigs.KeysOf(scene, placed.Name).Count} keys).", new JsonObject { ["rig"] = placed.Name });
    }

    // What a shot is of: where it stands, which way it faces (and its right hand), how tall and how wide it is, and its
    // footprint in its own frame (x along its right, y along its facing), which the camera keeps out of.
    private readonly record struct Subject(Vector3d Base, Vector3d Facing, Vector3d Right, double Height, double Width, Footprint? Ground)
    {
        public Vector3d Aim(double share) => Base + new Vector3d(0, 0, Height * share);
    }

    private readonly record struct Footprint(double MinX, double MinY, double MaxX, double MaxY);

    // How far outside a subject's footprint the camera stays, metres: near enough for a close shot of a face, far enough
    // that the lens is not inside a wall's skin.
    private const double Clearance = 0.75;

    private static Subject SubjectOf(AutomationContext context, MissionTask? task, ToolArguments? spec)
    {
        double? given = spec?.OptionalNumber("subjectHeight");
        if (task is null)
        {
            Vector3d point = spec?.OptionalVector("point") ?? throw new ToolException("A shot needs a 'subject' or a 'point'.");
            return new Subject(point, new Vector3d(0, 1, 0), new Vector3d(1, 0, 0), given ?? 1.8, given ?? 1.8, null);
        }

        Vector3d at = TaskPlacement.PositionMetres(task) ?? throw new ToolException($"{context.RefOf(task)} has no position to film.");
        Matrix3f turn = TaskPlacement.OrientationMatrix(task);
        Vector3d facing = new(turn.M12, turn.M22, 0);
        facing = facing.Length > 1e-6 ? facing * (1.0 / facing.Length) : new Vector3d(0, 1, 0);
        Vector3d right = new(facing.Y, -facing.X, 0);
        double height = given ?? 1.8;
        double width = height;
        Footprint? ground = null;

        // A height given overrides only the height: the model still says how wide it is and where its sides are.
        if (task.FindParameter("Model") is { Arguments: [Scripting.Qsc.QscStringLiteral { Value: { } model }] }
            && context.World.ModelBounds(model) is { } bounds)
        {
            Vector3d size = bounds.Max - bounds.Min;
            height = given ?? Math.Max(0.3, size.Z);
            width = Math.Max(0.3, Math.Max(size.X, size.Y));
            ground = new Footprint(bounds.Min.X, bounds.Min.Y, bounds.Max.X, bounds.Max.Y);
        }

        return new Subject(at, facing, right, height, width, ground);
    }

    private static ToolOutcome Compose(AutomationContext context, ToolArguments arguments)
    {
        MissionDocument document = context.Document;
        MissionTask scene = arguments.OptionalString("scene") is { } existing
            ? Scene(context, existing)
            : NewScene(context, arguments.OptionalString("name") ?? "Cutscene", arguments.Boolean("playAtStart"));
        if (arguments.Boolean("replace"))
        {
            foreach (CutsceneShot old in CutsceneModel.Shots(scene).Reverse())
            {
                context.History.Execute(new RemoveTaskCommand(document, old.Camera));
            }
        }

        (Vector3d A, Vector3d B)? line = null;
        if (arguments.Strings("line") is [var a, var b])
        {
            line = (Position(context, context.Resolve(a)), Position(context, context.Resolve(b)));
        }

        int? side = null;
        JsonArray made = [];
        int index = 0;
        foreach (ToolArguments spec in arguments.Objects("shots"))
        {
            MissionTask? task = context.ResolveOptional(spec.OptionalString("subject"));
            Subject subject = SubjectOf(context, task, spec);
            ShotPlan plan = Plan(subject, spec);

            bool mirrored = false;
            if (line is { } l)
            {
                int here = SideOf(l, plan.Keys[0].Eye);
                side ??= here;
                if (here != 0 && here != side)
                {
                    plan = plan with { Keys = [.. plan.Keys.Select(k => k with { Eye = Mirror(l, k.Eye), Look = Mirror(l, k.Look) })] };
                    mirrored = true;
                }
            }

            List<MissionTask> keys = [];
            MissionTask? after = CutsceneModel.Shots(scene) is { Count: > 0 } shots ? shots[^1].Camera : null;
            for (int k = 0; k < plan.Keys.Count; k++)
            {
                (Vector3d eye, Vector3d look, double hold) = plan.Keys[k];
                eye = AboveGround(context, eye);
                bool last = k == plan.Keys.Count - 1;
                MissionTask key = AddKey(context, scene, after, eye, look, hold, glide: !last, plan.Fov);
                key.Label = string.Create(CultureInfo.InvariantCulture, $"Shot {index + 1}");
                keys.Add(key);
                after = key;
            }

            if (keys.Count > 1 && task is { Id: > 0 } && (spec.Has("watch") ? spec.Boolean("watch") : true))
            {
                foreach (MissionTask key in keys)
                {
                    context.History.Execute(CutsceneModel.Watch(document, key, task.Id));
                }
            }

            if (keys.Count > 1)
            {
                Ease(context, scene, keys[0], spec.OptionalString("ease") ?? "inout");
            }

            made.Add((JsonNode)new JsonObject
            {
                ["shot"] = index + 1,
                ["keys"] = new JsonArray([.. keys.Select(k => (JsonNode)JsonValue.Create(context.RefOf(k))!)]),
                ["eye"] = ObjectJson.Metres(plan.Keys[0].Eye),
                ["mirrored"] = mirrored,
            });
            index++;
        }

        return new ToolOutcome(
            $"Composed {index} shot(s) in {context.RefOf(scene)} ({CutsceneModel.Length(scene):0.#} s). Check it with cutscene_preview.",
            new JsonObject { ["scene"] = context.RefOf(scene), ["shots"] = made });
    }

    private static Vector3d Position(AutomationContext context, MissionTask task) =>
        TaskPlacement.PositionMetres(task) ?? throw new ToolException($"{context.RefOf(task)} has no position.");

    private static Vector3d AboveGround(AutomationContext context, Vector3d eye) =>
        context.World.GroundHeight(eye.X, eye.Y) is { } ground && eye.Z < ground + 0.4 ? new Vector3d(eye.X, eye.Y, ground + 0.4) : eye;

    private static int SideOf((Vector3d A, Vector3d B) line, Vector3d p)
    {
        double cross = ((line.B.X - line.A.X) * (p.Y - line.A.Y)) - ((line.B.Y - line.A.Y) * (p.X - line.A.X));
        return Math.Abs(cross) < 1e-6 ? 0 : Math.Sign(cross);
    }

    private static Vector3d Mirror((Vector3d A, Vector3d B) line, Vector3d p)
    {
        double dx = line.B.X - line.A.X;
        double dy = line.B.Y - line.A.Y;
        double length2 = Math.Max((dx * dx) + (dy * dy), 1e-9);
        double t = (((p.X - line.A.X) * dx) + ((p.Y - line.A.Y) * dy)) / length2;
        double fx = line.A.X + (t * dx);
        double fy = line.A.Y + (t * dy);
        return new Vector3d((2 * fx) - p.X, (2 * fy) - p.Y, p.Z);
    }

    private readonly record struct ShotKey(Vector3d Eye, Vector3d Look, double Hold);

    private sealed record ShotPlan(IReadOnlyList<ShotKey> Keys, double Fov);

    // The camera keys of one shot: its distance from the share of the frame the subject fills, its height from the angle, its
    // bearing from the side, then the move's keys from there.
    private static ShotPlan Plan(Subject subject, ToolArguments spec)
    {
        double fov = Math.Clamp(spec.OptionalNumber("fov") ?? 60, 10, 120);
        double seconds = Math.Max(0.2, spec.OptionalNumber("seconds") ?? 3);
        string size = spec.OptionalString("size") ?? "medium";

        // How much of the frame's height the subject (or, for closer sizes, the part of it in frame) fills.
        (double fill, double aimShare) = size switch
        {
            "extreme-wide" => (0.08, 0.5),
            "wide" => (0.3, 0.5),
            "full" => (0.85, 0.55),
            "medium" => (1.9, 0.75),
            "close" => (4.5, 0.9),
            "extreme-close" => (9, 0.93),
            _ => throw new ToolException($"No shot size '{size}'."),
        };
        double verticalTangent = CameraLens.TangentOf(fov) * 0.75;
        double tall = Math.Max(subject.Height, subject.Width * 0.6);
        double distance = Math.Max(0.6, tall / (fill * 2 * verticalTangent));
        Vector3d aim = subject.Aim(aimShare);

        double elevation = (spec.OptionalString("angle") ?? "eye") switch
        {
            "eye" => 0,
            "high" => 30,
            "low" => -12,
            "overhead" => 80,
            string other => throw new ToolException($"No angle '{other}'."),
        };
        double bearing = (spec.OptionalString("side") ?? "three-quarter-left") switch
        {
            "front" => 0,
            "three-quarter-left" => 40,
            "left" => 90,
            "back" => 180,
            "right" => -90,
            "three-quarter-right" => -40,
            string other => throw new ToolException($"No side '{other}'."),
        };
        // A shot's size is measured from the side of the subject the camera faces, not its middle: a full shot of a deep
        // bunker taken from its centre's distance is a picture of its doorway.
        distance += DepthToward(subject, bearing);
        double facing = Math.Atan2(subject.Facing.Y, subject.Facing.X) * 180 / Math.PI;

        Vector3d EyeAt(double turnDegrees, double reach, double lift)
        {
            double heading = (facing + turnDegrees) * Math.PI / 180;
            double up = (elevation + lift) * Math.PI / 180;
            double flat = reach * Math.Cos(up);
            return aim + new Vector3d(Math.Cos(heading) * flat, Math.Sin(heading) * flat, reach * Math.Sin(up));
        }

        Vector3d start = EyeAt(bearing, distance, 0);
        Vector3d across = new(-(start.Y - aim.Y), start.X - aim.X, 0);
        across = across.Length > 1e-6 ? across * (1.0 / across.Length) : new Vector3d(1, 0, 0);
        string move = spec.OptionalString("move") ?? "static";
        List<ShotKey> keys = move switch
        {
            "static" => [new(start, aim, seconds)],
            "push-in" => [new(start, aim, seconds), new(EyeAt(bearing, distance * 0.55, 0), aim, 0)],
            "pull-out" => [new(EyeAt(bearing, distance * 0.55, 0), aim, seconds), new(start, aim, 0)],
            "crane-up" => [new(EyeAt(bearing, distance, -elevation * 0.5), aim, seconds), new(EyeAt(bearing, distance, 35), aim, 0)],
            "crane-down" => [new(EyeAt(bearing, distance, 35), aim, seconds), new(start, aim, 0)],
            "truck-left" => [new(start, aim, seconds), new(start - (across * (distance * 0.6)), aim - (across * (distance * 0.6)), 0)],
            "truck-right" => [new(start, aim, seconds), new(start + (across * (distance * 0.6)), aim + (across * (distance * 0.6)), 0)],
            "orbit-left" => Arc(EyeAt, bearing, bearing + 60, distance, 0, aim, seconds),
            "orbit-right" => Arc(EyeAt, bearing, bearing - 60, distance, 0, aim, seconds),
            "flyover" => Arc(EyeAt, 0, 180, Math.Max(distance, tall * 2), 45 - elevation, aim, seconds),
            _ => throw new ToolException($"No move '{move}'."),
        };
        return new ShotPlan([.. keys.Select(k => k with { Eye = OutsideOf(subject, k.Eye) })], fov);
    }

    // How far the subject's footprint reaches from where it stands toward a bearing (degrees from where it faces).
    private static double DepthToward(Subject subject, double bearingDegrees)
    {
        if (subject.Ground is not { } box)
        {
            return 0;
        }

        double turn = bearingDegrees * Math.PI / 180;
        double halfX = Math.Max(Math.Abs(box.MinX), Math.Abs(box.MaxX));
        double halfY = Math.Max(Math.Abs(box.MinY), Math.Abs(box.MaxY));
        return (Math.Abs(Math.Sin(turn)) * halfX) + (Math.Abs(Math.Cos(turn)) * halfY);
    }

    // An eye over the subject's footprint, below its top (a push-in's end, a medium shot of something low and long), moved out
    // through the nearest side until it is clear of it.
    private static Vector3d OutsideOf(Subject subject, Vector3d eye)
    {
        if (subject.Ground is not { } box || eye.Z > subject.Base.Z + subject.Height + Clearance)
        {
            return eye;
        }

        Vector3d d = eye - subject.Base;
        double x = (d.X * subject.Right.X) + (d.Y * subject.Right.Y);
        double y = (d.X * subject.Facing.X) + (d.Y * subject.Facing.Y);
        double west = x - (box.MinX - Clearance);
        double east = (box.MaxX + Clearance) - x;
        double south = y - (box.MinY - Clearance);
        double north = (box.MaxY + Clearance) - y;
        if (west <= 0 || east <= 0 || south <= 0 || north <= 0)
        {
            return eye;
        }

        double least = Math.Min(Math.Min(west, east), Math.Min(south, north));
        if (least == west)
        {
            x = box.MinX - Clearance;
        }
        else if (least == east)
        {
            x = box.MaxX + Clearance;
        }
        else if (least == south)
        {
            y = box.MinY - Clearance;
        }
        else
        {
            y = box.MaxY + Clearance;
        }

        Vector3d flat = (subject.Right * x) + (subject.Facing * y);
        return new Vector3d(subject.Base.X + flat.X, subject.Base.Y + flat.Y, eye.Z);
    }

    // Keys round an arc, one every 15 degrees or so, each holding its share of the time.
    private static List<ShotKey> Arc(Func<double, double, double, Vector3d> eyeAt, double from, double to, double reach, double lift, Vector3d aim, double seconds)
    {
        int spans = Math.Max(2, (int)Math.Ceiling(Math.Abs(to - from) / 15));
        List<ShotKey> keys = [];
        for (int i = 0; i <= spans; i++)
        {
            double t = i / (double)spans;
            double arch = lift * Math.Sin(Math.PI * t);
            keys.Add(new ShotKey(eyeAt(from + ((to - from) * t), reach, arch), aim, i < spans ? seconds / spans : 0));
        }

        return keys;
    }

    private static async Task<ToolOutcome> PreviewAsync(AutomationContext context, ToolArguments arguments, CancellationToken cancellation)
    {
        MissionDocument document = context.Document;
        MissionTask scene = Scene(context, arguments.String("scene"));
        IReadOnlyList<CutsceneShot> shots = CutsceneModel.Shots(scene);
        if (shots.Count == 0)
        {
            throw new ToolException($"{context.RefOf(scene)} has no shots yet.");
        }

        CutsceneKey[] keys = [.. shots.Select(static s => CutsceneMoves.KeyOf(s.Camera))];
        float scale = (float)CutsceneModel.TimeScale(scene);
        double[] times = arguments.Has("times")
            ? ToolArguments.Numbers(arguments.Json["times"], "times")
            : [.. shots.Where(static s => !CutsceneEasing.IsHelper(s.Camera)).Select(static s => s.Start + (s.Length / 2))];
        int width = Math.Clamp(arguments.OptionalInteger("width") ?? 480, 64, 1280);
        int height = Math.Clamp(arguments.OptionalInteger("height") ?? 270, 64, 720);
        List<McpImage> images = [];
        JsonArray frames = [];
        foreach (double time in times.Take(12))
        {
            cancellation.ThrowIfCancellationRequested();
            CutscenePathPoint point = CutsceneCameraMath.Evaluate(keys, scale, time, -1f);
            CutsceneMoves.Angles angles = CutsceneMoves.AnglesAt(keys, scale, time);
            Vector3d eye = point.Position * (1.0 / WorldUnits.PerMetre);
            Matrix3f turn = Matrix3f.FromEngineEulerAngles((float)angles.Alpha, (float)angles.Beta, (float)angles.Gamma);
            Vector3d look = eye + new Vector3d(turn.M13, turn.M23, turn.M33);
            MissionTask camera = shots[Math.Clamp(point.Current, 0, shots.Count - 1)].Camera;
            if (Id(camera, "Target task ID") is > 0 and int watched
                && document.EnumerateTasks().FirstOrDefault(t => t.Id == watched) is { } target
                && TaskPlacement.PositionMetres(target) is { } there)
            {
                look = there + new Vector3d(0, 0, 1.2);
            }

            byte[] png = await context.World.RenderViewAsync(eye, look, width, height, point.FieldOfView).ConfigureAwait(true)
                ?? throw new ToolException("This host cannot draw the world (it has no picture); preview needs the editor with a window.");
            images.Add(new McpImage(png));
            frames.Add((JsonNode)new JsonObject
            {
                ["at"] = Math.Round(time, 2),
                ["shot"] = context.RefOf(camera),
                ["eye"] = ObjectJson.Metres(eye),
                ["look"] = ObjectJson.Metres(look),
            });
        }

        return new ToolOutcome($"{images.Count} frame(s) of {context.RefOf(scene)}, in order.", new JsonObject { ["frames"] = frames }) { Images = images };
    }

    // Whether a scene plays from the level's start: the first game's by its 'Initial run' flag, the second's (which has none) by
    // a Run script that holds until it has finished.
    private static bool PlaysAtStart(MissionTask scene) =>
        scene.FindParameter("Initial run") is { } initial
            ? initial.Arguments is [var value] && ScriptValues.TryGetBool(value, out bool plays) && plays
            : scene.FindParameter("Run") is { Arguments: [QscStringLiteral { Value: var run }] } && run.Replace(" ", string.Empty, StringComparison.Ordinal) == $"!CutScene_{scene.Id}.isFinished";
}
