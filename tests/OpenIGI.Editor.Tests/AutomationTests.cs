using System.Text.Json.Nodes;
using OpenIGI.Core.Numerics;
using OpenIGI.Editor.Automation;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Engine.Tasks;
using OpenIGI.Mcp;
using OpenIGI.Scripting.Qsc;
using OpenIGI.Scripting.Qvm;
using Xunit;

namespace OpenIGI.Editor.Tests;

/// <summary>The editor's automation: tools served over the protocol, each edit one undoable step, failures leaving nothing behind.</summary>
public sealed class AutomationTests
{
    private const string Sample = """
        Task_DeclareParameters("EditRigidObj", "Position", "ObjectPos", "Orientation", "Real32x9", "Model", "String16");
        Task_DeclareParameters("Fence", "Position", "ObjectPos", "Gamma", "Angle", "Height", "Real32");
        Task_New(-1, "Container", "Root",
        	Task_New(7, "EditRigidObj", "Crate", 1.0, 2.0, 0, 0.0, 0.0, 0.5, "4_crate"));
        """;

    /// <summary>Closing an editor cancels both queued tools and tools waiting for their next frame.</summary>
    [Fact]
    public async Task Editor_shutdown_releases_automation_callers_without_another_frame()
    {
        int changes = 0;
        EditorThread editor = new();
        Task<int> waiting = editor.RunAsync(async () =>
        {
            changes++;
            await Task.Yield();
            return ++changes;
        }, CancellationToken.None);
        editor.Pump(TimeSpan.FromSeconds(1));
        Assert.Equal(1, changes);
        Task<int> queued = editor.RunAsync(() => Task.FromResult(++changes), CancellationToken.None);

        editor.Dispose();
        Task<int> late = editor.RunAsync(() => Task.FromResult(++changes), CancellationToken.None);
        foreach (Task<int> call in new[] { waiting, queued, late })
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call.WaitAsync(TimeSpan.FromSeconds(2)));
        }

        editor.Pump(TimeSpan.FromSeconds(1));
        Assert.Equal(1, changes);
    }

    /// <summary>Stopping one automation connection leaves other calls and future frames available.</summary>
    [Fact]
    public async Task Cancelled_automation_calls_never_apply_their_edits()
    {
        using EditorThread editor = new();
        using CancellationTokenSource cancelled = new();
        int changes = 0;
        Task<int> abandoned = editor.RunAsync(() => Task.FromResult(++changes), cancelled.Token);
        await cancelled.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => abandoned.WaitAsync(TimeSpan.FromSeconds(2)));

        Task<int> active = editor.RunAsync(async () =>
        {
            await Task.Yield();
            return ++changes;
        }, CancellationToken.None);
        editor.Pump(TimeSpan.FromSeconds(1));
        Assert.Equal(0, changes);
        editor.Pump(TimeSpan.FromSeconds(1));
        Assert.Equal(1, await active.WaitAsync(TimeSpan.FromSeconds(2)));
    }

    /// <summary>The automation catalogue reports the same module help and exported fields as the visual editor.</summary>
    [Fact]
    public async Task Task_details_include_active_module_help_and_fields()
    {
        FakeSession session = new(MissionDocument.Read(QscParser.ParseScript(Sample, QvmProgram.IgiVersion)))
        {
            Facts = new ScriptMissionFacts(
                new Game.Igi1.Igi1Runtime().CreatePackage().Authoring,
                new Scripting.Vocabulary.ScriptVocabulary()
                    .AddHelp([("Fence", "", "Barrier"), ("Fence", "Height", "Height of the barrier")])
                    .AddFields("Fence", [new("isOpen", Scripting.Vocabulary.ScriptType.Bool, "Gate state")])),
        };
        AutomationToolbox toolbox = new(AutomationServer.StandardTools(session.Facts.Authoring), new AutomationContext(session, new FakeWorld()), new InlineThread());
        McpServer server = AutomationServer.Create(toolbox, null, null, "test", OpenIGI.Core.Diagnostics.NullLogger.Instance);
        JsonNode response = Parse(await server.HandleAsync("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"task_type","arguments":{"type":"Fence"}}}""", CancellationToken.None));
        JsonNode data = response["result"]!["structuredContent"]!;
        Assert.Equal("Barrier", data["help"]!.GetValue<string>());
        Assert.Equal("Height of the barrier", data["parameters"]![2]!["help"]!.GetValue<string>());
        Assert.Equal("isOpen", data["fields"]![0]!["name"]!.GetValue<string>());
        Assert.Equal("Gate state", data["fields"]![0]!["help"]!.GetValue<string>());
    }

    /// <summary>The server introduces itself, lists the tools and runs one, its answer both text and structured JSON.</summary>
    [Fact]
    public async Task Protocol_lists_and_calls_tools()
    {
        (McpServer server, _) = Make();

        JsonNode init = Parse(await server.HandleAsync("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18"}}""", CancellationToken.None));
        Assert.Equal("2025-06-18", init["result"]!["protocolVersion"]!.GetValue<string>());
        Assert.NotNull(init["result"]!["capabilities"]!["tools"]);

        JsonNode list = Parse(await server.HandleAsync("""{"jsonrpc":"2.0","id":2,"method":"tools/list"}""", CancellationToken.None));
        string[] names = [.. list["result"]!["tools"]!.AsArray().Select(static t => t!["name"]!.GetValue<string>())];
        Assert.Contains("objects_create", names);
        Assert.Contains("mission_validate", names);

        JsonNode found = Parse(await server.HandleAsync("""{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"objects_find","arguments":{"type":"EditRigidObj"}}}""", CancellationToken.None));
        Assert.False(found["result"]!["isError"]!.GetValue<bool>());
        Assert.Equal("#7", found["result"]!["structuredContent"]!["objects"]![0]!["ref"]!.GetValue<string>());

        Assert.Null(await server.HandleAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""", CancellationToken.None));
        JsonNode unknown = Parse(await server.HandleAsync("""{"jsonrpc":"2.0","id":4,"method":"nope"}""", CancellationToken.None));
        Assert.Equal(McpException.MethodNotFound, unknown["error"]!["code"]!.GetValue<int>());
    }

    /// <summary>Objects made in one call are one history step, and undoing it gives back the mission's exact bytes.</summary>
    [Fact]
    public async Task A_call_is_one_step_that_undoes_to_the_original_bytes()
    {
        (_, FakeSession session) = Make(out AutomationToolbox toolbox);
        byte[] before = session.Document!.ToImage();

        McpToolResult made = await toolbox.CallToolAsync(
            "objects_create",
            Json("""{"objects":[{"type":"EditRigidObj","label":"Box A","position":[10,20,0],"parameters":{"Model":"4_box"},"withId":true},{"type":"Fence","label":"Wire","position":[0,0,0],"heading":90}]}"""),
            CancellationToken.None);

        Assert.False(made.IsError, Text(made));
        Assert.Single(session.History.Done);
        MissionTask box = session.Document.EnumerateTasks().Single(static t => t.Label == "Box A");
        Assert.True(box.Id > 0);
        Assert.Equal("4_box", ((QscStringLiteral)box.FindParameter("Model")!.Arguments[0]).Value);

        Assert.True(session.History.Undo());
        Assert.Equal(before, session.Document.ToImage());
    }

    /// <summary>A call that fails part of the way reverses what it did first: nothing reaches the mission or its history.</summary>
    [Fact]
    public async Task A_failing_call_leaves_the_mission_as_it_was()
    {
        (_, FakeSession session) = Make(out AutomationToolbox toolbox);
        byte[] before = session.Document!.ToImage();

        McpToolResult failed = await toolbox.CallToolAsync(
            "objects_create",
            Json("""{"objects":[{"type":"EditRigidObj","label":"Fine"},{"type":"NoSuchType"}]}"""),
            CancellationToken.None);

        Assert.True(failed.IsError);
        Assert.Contains("NoSuchType", Text(failed), StringComparison.Ordinal);
        Assert.Empty(session.History.Done);
        Assert.Equal(before, session.Document.ToImage());
    }

    /// <summary>Positions are written in metres and turns in degrees; the mission holds world units and radians.</summary>
    [Fact]
    public async Task Placement_is_in_metres_and_degrees()
    {
        (_, FakeSession session) = Make(out AutomationToolbox toolbox);

        McpToolResult placed = await toolbox.CallToolAsync("objects_place", Json("""{"refs":["#7"],"position":[1,2,3],"rotation":[0,0,90]}"""), CancellationToken.None);

        Assert.False(placed.IsError, Text(placed));
        MissionTask crate = session.Document!.EnumerateTasks().Single(static t => t.Id == 7);
        Assert.True(crate.FindParameter("Position")!.TryGetNumbers(out double[] units));
        Assert.Equal([WorldUnits.PerMetre, 2 * WorldUnits.PerMetre, 3 * WorldUnits.PerMetre], units);
        Assert.True(crate.FindParameter("Orientation")!.TryGetNumbers(out double[] radians));
        Assert.Equal(Math.PI / 2, radians[2], 5);

        McpToolResult read = await toolbox.CallToolAsync("object_get", Json("""{"refs":["#7"]}"""), CancellationToken.None);
        JsonNode position = read.Structured!["objects"]![0]!["parameters"]!["Position"]!["value"]!;
        Assert.Equal([1.0, 2.0, 3.0], position.AsArray().Select(static v => v!.GetValue<double>()));
    }

    /// <summary>Standing an object on the ground asks the world for the surface under it.</summary>
    [Fact]
    public async Task On_ground_stands_on_the_surface_below()
    {
        (_, FakeSession session) = Make(out AutomationToolbox toolbox);

        McpToolResult placed = await toolbox.CallToolAsync("objects_place", Json("""{"refs":["Crate"],"position":[5,5,100],"onGround":true,"heightAboveGround":0.5}"""), CancellationToken.None);

        Assert.False(placed.IsError, Text(placed));
        Assert.Equal(FakeWorld.Ground + 0.5, TaskPlacement.PositionMetres(session.Document!.EnumerateTasks().Single(static t => t.Id == 7))!.Value.Z, 6);
    }

    /// <summary>Every design guide is in the build and every prompt writes its workflow, with the brief in it.</summary>
    [Fact]
    public async Task Guides_and_prompts_are_served()
    {
        DesignLibrary library = new();
        foreach (McpResource guide in library.ListResources())
        {
            McpResourceText text = await library.ReadResourceAsync(guide.Uri, CancellationToken.None);
            Assert.StartsWith("# ", text.Text, StringComparison.Ordinal);
        }

        foreach (McpPrompt prompt in library.ListPrompts())
        {
            (_, string message) = library.GetPrompt(prompt.Name, new Dictionary<string, string> { ["brief"] = "a radar outpost at night" });
            Assert.False(string.IsNullOrWhiteSpace(message));
            Assert.True(prompt.Arguments.Count == 0 || message.Contains("a radar outpost at night", StringComparison.Ordinal), prompt.Name);
        }
    }

    /// <summary>A call naming an argument the tool does not take, or missing one it needs, is refused with what it takes.</summary>
    [Fact]
    public async Task A_call_with_a_wrong_argument_is_refused_with_the_ones_the_tool_takes()
    {
        (_, FakeSession session) = Make(out AutomationToolbox toolbox);

        McpToolResult unknown = await toolbox.CallToolAsync("object_get", Json("""{"ref":"#7"}"""), CancellationToken.None);
        McpToolResult missing = await toolbox.CallToolAsync("objects_place", Json("""{"position":[1,2,3]}"""), CancellationToken.None);

        Assert.True(unknown.IsError);
        Assert.Contains("has no argument 'ref'", Text(unknown), StringComparison.Ordinal);
        Assert.Contains("refs", Text(unknown), StringComparison.Ordinal);
        Assert.True(missing.IsError);
        Assert.Contains("needs 'refs'", Text(missing), StringComparison.Ordinal);
        Assert.Empty(session.History.Done);
    }

    /// <summary>
    /// Each objective row reads a latch that stays set once its condition has held, the level flow completes on all of them,
    /// a condition naming nothing is warned of, and the whole call undoes to the mission's exact bytes.
    /// </summary>
    [Fact]
    public async Task Objectives_are_latched_end_the_mission_and_undo_as_one_step()
    {
        (_, FakeSession session) = Make(out AutomationToolbox toolbox, Objectives);
        byte[] before = session.Document!.ToImage();

        McpToolResult set = await toolbox.CallToolAsync(
            "objectives_set",
            Json("""{"objectives":[{"key":"M1_OBJ1","at":"#40","done":"HumanSoldier_40.isDead"},{"key":"M1_OBJ2","done":"HumanSoldier_99.isDead"}]}"""),
            CancellationToken.None);

        Assert.False(set.IsError, Text(set));
        Assert.Single(session.History.Done);
        MissionDocument document = session.Document;
        MissionTask list = document.EnumerateTasks().Single(static t => t.TypeName == "DefineComputerObjective");
        MissionTask latch = document.EnumerateTasks().Single(static t => t.Label == "Objective 1 done");
        Assert.Equal($"EditVariable_{latch.Id}.nValue == 0 && (HumanSoldier_40.isDead)", Value(latch, "Add"));
        Assert.Equal($"EditVariable_{latch.Id}.nValue", Value(list, "Objective 1 Complete Expression"));
        Assert.True(list.FindParameter("Objective 1 Link To Position")!.TryGetNumbers(out double[] link));
        Assert.Equal(40, link[0]);
        MissionTask second = document.EnumerateTasks().Single(static t => t.Label == "Objective 2 done");
        Assert.Equal($"EditVariable_{latch.Id}.nValue && EditVariable_{second.Id}.nValue", Value(document.EnumerateTasks().Single(static t => t.TypeName == "LevelFlow"), "Complete"));
        Assert.Contains("'HumanSoldier_99' names no object", set.Structured!["warnings"]![0]!.GetValue<string>(), StringComparison.Ordinal);

        McpToolResult read = await toolbox.CallToolAsync("objectives_get", [], CancellationToken.None);
        Assert.Equal("HumanSoldier_40.isDead", read.Structured!["objectives"]![0]!["done"]!.GetValue<string>());

        Assert.True(session.History.Undo());
        Assert.Equal(before, session.Document.ToImage());
    }

    /// <summary>
    /// A WAV comes in as the game's own sound beside a definition in the mission's sounds script; a name the game already
    /// defines is refused, and undoing takes both files away.
    /// </summary>
    /// <param name="sequel">Whether a location's definitions also apply.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_sound_comes_in_with_its_definition_and_undoes_away(bool sequel)
    {
        Game.Hosting.SimulationPackage title = sequel ? new Game.Igi2.Igi2Runtime().CreatePackage() : new Game.Igi1.Igi1Runtime().CreatePackage();
        (_, FakeSession session) = Make(out AutomationToolbox toolbox, title: title);
        int version = title.Runtime.Formats.QvmVersions[0];
        string source = sequel ? "missions/location0/common/sounds/sounds.qvm" : "common/sounds/sounds.qvm";
        session.Files[source] = QscCompiler.Compile(QscParser.ParseScript(
            """DefineGroup("WEAPONS", DefineSound("ak47_1", "AK47_1", 0, 0, 0, 1, 0, 200.0, -1, -1, -1, -1, FALSE));""", version));
        byte[] wav = new byte[48];
        "RIFF"u8.CopyTo(wav);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4), 40);
        "WAVEfmt "u8.CopyTo(wav.AsSpan(8));
        byte[] format = [16, 0, 0, 0, 1, 0, 1, 0, 0x22, 0x56, 0, 0, 0x44, 0xAC, 0, 0, 2, 0, 16, 0];
        format.CopyTo(wav.AsSpan(16));
        "data"u8.CopyTo(wav.AsSpan(36));
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40), 4);
        string data = Convert.ToBase64String(wav);

        McpToolResult taken = await toolbox.CallToolAsync("sound_import", Json($$"""{"data":"{{data}}","name":"ak47_1"}"""), CancellationToken.None);
        McpToolResult made = await toolbox.CallToolAsync("sound_import", Json($$"""{"data":"{{data}}","name":"Radio_Tone","loop":true}"""), CancellationToken.None);

        Assert.True(taken.IsError);
        Assert.Contains("already has 'ak47_1'", Text(taken), StringComparison.Ordinal);
        Assert.False(made.IsError, Text(made));
        Assert.Equal("ILSF"u8.ToArray(), session.Files["missions/location0/level1/sounds/radio_tone.wav"][..4]);
        Assert.Equal(version, QvmProgram.Read(session.Files["missions/location0/level1/sounds/sounds.qvm"]).Version);
        Assert.Contains(
            "DefineGroup(\"EDITOR SOUNDS\", DefineSound(\"radio_tone\", \"RADIO_TONE\"",
            QscPrinter.Print(QscDecompiler.Decompile(session.Files["missions/location0/level1/sounds/sounds.qvm"])).Replace("\n\t", " ", StringComparison.Ordinal),
            StringComparison.Ordinal);
        McpToolResult listed = await toolbox.CallToolAsync("sounds_list", Json("""{"filter":"radio"}"""), CancellationToken.None);
        Assert.True(listed.Structured!["sounds"]![0]!["loop"]!.GetValue<bool>());

        Assert.True(session.History.Undo());
        Assert.False(session.Files.ContainsKey("missions/location0/level1/sounds/radio_tone.wav"));
        Assert.False(session.Files.ContainsKey("missions/location0/level1/sounds/sounds.qvm"));
    }

    /// <summary>A sound cued on a scene's clock plays while the scene runs between its moments, and the scene lists it as a cue.</summary>
    [Fact]
    public async Task A_sound_cued_on_a_scene_reads_its_clock_and_is_listed_among_its_cues()
    {
        (_, FakeSession session) = Make(out AutomationToolbox toolbox, Scenes);
        session.Files["common/sounds/sounds.qvm"] = QscCompiler.Compile(QscParser.ParseScript(
            """DefineGroup("VOICE", DefineSound("radio_tone", "RADIO_TONE", 0, 0, 0, 1, 0, 200.0, -1, -1, -1, -1, FALSE));""", QvmProgram.IgiVersion));

        McpToolResult missing = await toolbox.CallToolAsync("cutscene_cue_sound", Json("""{"scene":"#50","sound":"no_such"}"""), CancellationToken.None);
        McpToolResult cued = await toolbox.CallToolAsync("cutscene_cue_sound", Json("""{"scene":"#50","sound":"radio_tone","from":1.5,"until":4}"""), CancellationToken.None);

        Assert.True(missing.IsError);
        Assert.False(cued.IsError, Text(cued));
        Assert.Equal("CutScene_50.isRun && CutScene_50.nTick > 1.5*GAME_FREQUENCY && CutScene_50.nTick < 4*GAME_FREQUENCY", cued.Structured!["condition"]!.GetValue<string>());
        MissionTask sound = session.Document!.EnumerateTasks().Single(static t => t.TypeName == "ConditionalSound");
        Assert.Equal("radio_tone", Value(sound, "SoundDef"));
        McpToolResult listed = await toolbox.CallToolAsync("cutscene_list", Json("""{"scene":"#50"}"""), CancellationToken.None);
        Assert.Equal(1.5, listed.Structured!["scenes"]![0]!["cues"]![0]!["at"]!.GetValue<double>());
    }

    /// <summary>
    /// Shots keep the camera out of what they film: a push-in's end and a close shot stop outside a bunker, a height given for
    /// it changing only how tall it is framed, not how deep its model says it is.
    /// </summary>
    [Fact]
    public async Task Composed_shots_keep_the_camera_out_of_what_they_film()
    {
        _ = Make(out AutomationToolbox toolbox, Scenes.Replace(
            "Task_DeclareParameters(\"ConditionalSound\"",
            "Task_DeclareParameters(\"EditCamera\", \"Position\", \"ObjectPos\", \"Alpha\", \"Real32\", \"Beta\", \"Real32\", \"Gamma\", \"Real32\", \"FOV\", \"Real32\", \"Duration\", \"Real32\", \"Smooth to next\", \"bool8\", \"Link task ID\", \"Int32\", \"Target task ID\", \"Int32\", \"Time of day\", \"Real32\");\n"
                + "Task_DeclareParameters(\"EditRigidObj\", \"Position\", \"ObjectPos\", \"Orientation\", \"Real32x9\", \"Model\", \"String16\");\n"
                + "Task_DeclareParameters(\"ConditionalSound\"",
            StringComparison.Ordinal));
        McpToolResult wall = await toolbox.CallToolAsync(
            "objects_create",
            Json($$"""{"objects":[{"type":"EditRigidObj","label":"Bunker","position":[0,0,{{FakeWorld.Ground}}],"heading":0,"parameters":{"Model":"4_bunker"},"withId":true}]}"""),
            CancellationToken.None);
        Assert.False(wall.IsError, Text(wall));

        McpToolResult composed = await toolbox.CallToolAsync(
            "cutscene_compose",
            Json("""{"scene":"#50","shots":[{"subject":"Bunker","subjectHeight":1,"size":"full","side":"front","move":"push-in"},{"subject":"Bunker","subjectHeight":1,"size":"close","angle":"low","side":"three-quarter-left","move":"orbit-left"}]}"""),
            CancellationToken.None);
        Assert.False(composed.IsError, Text(composed));

        McpToolResult listed = await toolbox.CallToolAsync("cutscene_list", Json("""{"scene":"#50"}"""), CancellationToken.None);
        JsonArray shots = listed.Structured!["scenes"]![0]!["shots"]!.AsArray();
        Assert.NotEmpty(shots);
        foreach (JsonNode? shot in shots)
        {
            double[] eye = [.. shot!["eye"]!.AsArray().Select(static v => v!.GetValue<double>())];
            bool inside = Math.Abs(eye[0]) < 3.6 && Math.Abs(eye[1]) < 2.6 && eye[2] < FakeWorld.Ground + 3.8;
            Assert.False(inside, $"A camera stands in the bunker at {string.Join(", ", eye)}.");
        }
    }

    private const string Scenes = """
        Task_DeclareParameters("CutScene", "Run", "VarString", "Time scale", "Real32");
        Task_DeclareParameters("ConditionalSound", "Condition", "VarString", "SoundDef", "String32", "Position", "ObjectPos", "Simple", "bool8", "OneShot", "bool8", "Relative to microphone", "bool8");
        Task_New(-1, "Container", "Root",
        	Task_New(50, "CutScene", "Intro", "", 1.0));
        """;

    private const string Objectives = """
        Task_DeclareParameters("HumanSoldier", "Position", "ObjectPos");
        Task_DeclareParameters("EditVariable", "Add", "VarString", "Sub", "VarString");
        Task_DeclareParameters("LevelFlow", "Complete", "VarString", "Failed", "VarString");
        Task_DeclareParameters("DefineComputerObjective",
        	"Objective 1 Text Resource", "String32", "Objective 1 Link To Position", "Int32", "Objective 1 Complete Expression", "VarString", "Objective 1 Failed Expression", "VarString",
        	"Objective 2 Text Resource", "String32", "Objective 2 Link To Position", "Int32", "Objective 2 Complete Expression", "VarString", "Objective 2 Failed Expression", "VarString");
        Task_New(-1, "Container", "Root",
        	Task_New(40, "HumanSoldier", "Commander", 0.0, 0.0, 0.0),
        	Task_New(41, "LevelFlow", "Flow", "", ""));
        """;

    private static string Value(MissionTask task, string parameter) => ((QscStringLiteral)task.FindParameter(parameter)!.Arguments[0]).Value;

    private static (McpServer Server, FakeSession Session) Make() => Make(out _);

    private static (McpServer Server, FakeSession Session) Make(out AutomationToolbox toolbox, string mission = Sample, Game.Hosting.SimulationPackage? title = null)
    {
        title ??= new Game.Igi1.Igi1Runtime().CreatePackage();
        FakeSession session = new(MissionDocument.Read(QscParser.ParseScript(mission, title.Runtime.Formats.QvmVersions[0])))
        {
            TitleId = title.Title.Id,
            Facts = new ScriptMissionFacts(title.Authoring),
        };
        toolbox = new AutomationToolbox(AutomationServer.StandardTools(session.Facts.Authoring), new AutomationContext(session, new FakeWorld()), new InlineThread());
        return (AutomationServer.Create(toolbox, null, null, "test", OpenIGI.Core.Diagnostics.NullLogger.Instance), session);
    }

    private static JsonObject Json(string text) => JsonNode.Parse(text)!.AsObject();

    private static JsonNode Parse(string? text) => JsonNode.Parse(text ?? throw new InvalidOperationException("No reply."))!;

    private static string Text(McpToolResult result) => string.Join('\n', result.Content.OfType<McpText>().Select(static t => t.Text));

    private sealed class InlineThread : IEditorThread
    {
        public Task<T> RunAsync<T>(Func<Task<T>> work, CancellationToken cancellation) => work();
    }

    private sealed class FakeSession(MissionDocument document) : IAutomationSession
    {
        public string TitleId { get; init; } = "igi1";

        public IReadOnlyList<AutomationMission> Missions { get; } = [new(1, "Test", "missions/location0/level1", string.Empty)];

        public AutomationMission? OpenMission => Missions[0];

        public bool IsLoading => false;

        public string? LoadError => null;

        public MissionDocument? Document { get; } = document;

        public EditHistory History { get; } = new();

        public required IMissionFacts Facts { get; init; }

        public string? ProjectDirectory => null;

        public IReadOnlyList<MissionTask> Selection { get; set; } = [];

        public bool RequestOpen(int missionId) => missionId == 1;

        public bool Save() => true;

        public bool ReloadLevel() => true;

        public (int? Id, string? Problem) CreateMission(MissionCreation request) => (null, "Not here.");

        public void Reveal(MissionTask task)
        {
        }

        public void Notify(string message)
        {
        }

        public Dictionary<string, byte[]> Files { get; } = [];

        public byte[]? ReadGameFile(string gamePath) => Files.TryGetValue(gamePath, out byte[]? bytes) ? bytes : null;

        public bool WriteProjectFile(string gamePath, byte[]? bytes)
        {
            if (bytes is null)
            {
                Files.Remove(gamePath);
            }
            else
            {
                Files[gamePath] = bytes;
            }

            return true;
        }
    }

    private sealed class FakeWorld : IAutomationWorld
    {
        public const double Ground = 12.25;

        public IReadOnlyList<string> ModelNames => ["4_crate", "4_box"];

        public double? GroundHeight(double xMetres, double yMetres) => Ground;

        public double? SurfaceBelow(Vector3d pointMetres, double reachMetres) => Ground;

        public (Vector3d Min, Vector3d Max)? ModelBounds(string model) =>
            model == "4_bunker" ? (new Vector3d(-3.5, -2.5, 0), new Vector3d(3.5, 2.5, 3.8)) : null;

        public Task<byte[]?> RenderViewAsync(Vector3d eyeMetres, Vector3d lookAtMetres, int width, int height, double lensTangent) => Task.FromResult<byte[]?>(null);

        public Task<(byte[] Png, double West, double South, double East, double North)?> RenderOverheadAsync(int maxPixels) =>
            Task.FromResult<(byte[], double, double, double, double)?>(null);
    }
}
