using OpenIGI.Editor.Automation;
using OpenIGI.Editor.Core.Graphs;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1;
using OpenIGI.Game.Igi2;
using OpenIGI.Scripting.Expressions;
using OpenIGI.Scripting.Qsc;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Vocabulary;
using Xunit;

namespace OpenIGI.Editor.Tests;

/// <summary>One editor can open either title without inferring the game from an id or a task's spelling.</summary>
public sealed class MissionAuthoringTests
{
    private static readonly SimulationPackage First = new Igi1Runtime().CreatePackage();
    private static readonly SimulationPackage Second = new Igi2Runtime().CreatePackage();

    /// <summary>New scripts follow each game's bytecode version and patrol event handling.</summary>
    [Fact]
    public void Guard_orders_round_trip_through_each_titles_format()
    {
        AiGuardOrders orders = new() { PatrolPathId = 2405, ViewLength = 72.5f };
        foreach (SimulationPackage game in new[] { First, Second })
        {
            GuardScriptFormat format = game.Authoring.GuardScripts;
            byte[] written = format.Create(orders);
            Assert.Equal(game.Runtime.Formats.QvmVersions[0], QvmProgram.Read(written).Version);
            Assert.Equal(orders, AiGuardScript.Read(QvmProgram.Read(written)));
            Assert.Equal(written, format.Edit(written, orders));
            string text = QscPrinter.Print(QscDecompiler.Decompile(written));
            Assert.Equal(game == Second, text.Contains("AIFunction_PassEventOnToSquad", StringComparison.Ordinal));
        }
    }

    /// <summary>Text and graph edits preserve the image settings that a source listing cannot encode.</summary>
    [Fact]
    public void Replacing_source_retains_the_original_vm_limits_and_file_information()
    {
        QscScript original = new([], QvmProgram.Igi2Version)
        {
            RequestedStackSizeBytes = 2048,
            RequestedMaxLocals = 12,
            FileInfo = new byte[] { 1, 3, 5, 7 },
        };
        QscScript source = QscParser.ParseScript("AIFunction_DefaultHandler();", original.Version);
        QscScript reloaded = QscDecompiler.Decompile(QscCompiler.Compile(original.WithStatements(source.Statements)));
        Assert.Equal(original.Version, reloaded.Version);
        Assert.Equal(original.RequestedStackSizeBytes, reloaded.RequestedStackSizeBytes);
        Assert.Equal(original.RequestedMaxLocals, reloaded.RequestedMaxLocals);
        Assert.Equal(original.FileInfo.ToArray(), reloaded.FileInfo.ToArray());
        Assert.Equal(QscPrinter.Print(source), QscPrinter.Print(reloaded));
    }

    /// <summary>Only actions implemented for the current game's scripts and level packs are offered.</summary>
    [Fact]
    public void Tools_and_guides_follow_the_package()
    {
        Assert.Equal(["ai.addguard", "tool.patrol", "panel:rules", "panel:rules", "play.start"], MissionGuide.For(First.Authoring).Select(s => s.Show));
        Assert.Equal(["panel:rules", "panel:rules", "play.start"], MissionGuide.For(Second.Authoring).Select(s => s.Show));
        Assert.True(First.Authoring.CanSolveMission);
        Assert.False(Second.Authoring.CanSolveMission);
        CheckTools(First.Authoring, expected: true);
        CheckTools(Second.Authoring, expected: false);
        CheckTools(First.Authoring with { CanImportGeometry = false, CanCreateBlankMission = false, CanCueConditionalSound = false }, expected: false);

        static void CheckTools(MissionAuthoring authoring, bool expected)
        {
            Dictionary<string, AutomationTool> tools = AutomationServer.StandardTools(authoring).ToDictionary(static t => t.Name);
            Assert.True(tools.ContainsKey("mission_validate"));
            Assert.True(tools.ContainsKey("objects_create"));
            Assert.Equal(expected, tools.ContainsKey("asset_build"));
            Assert.Equal(expected, tools.ContainsKey("asset_import"));
            Assert.Equal(expected, tools.ContainsKey("cutscene_cue_sound"));
            Assert.Equal(expected, tools["mission_create"].Schema["properties"]!["blank"] is not null);
        }
    }

    /// <summary>Graph badges, latch recognition and the Problems panel compile through the selected dialect.</summary>
    [Fact]
    public void Comments_use_the_selected_dialect_everywhere()
    {
        MissionDocument document = MissionDocument.Read(QscParser.ParseScript("""
            Task_DeclareParameters("EditVariable", "Add", "VarString", "Sub", "VarString");
            Task_New(5, "EditVariable", "once", "EditVariable_5.nValue == 0 && 1 // trigger", "");
            """, QvmProgram.Igi2Version));
        Assert.Equal(LevelExpressionDialect.Igi1, First.Authoring.Dialect);
        Assert.Equal(LevelExpressionDialect.Igi2, Second.Authoring.Dialect);
        Assert.Null(Latch(First));
        Assert.NotNull(Latch(Second));
        Assert.Contains(MissionValidator.Validate(document, Facts(First)), static issue => issue.Check == "Logic");
        Assert.DoesNotContain(MissionValidator.Validate(document, Facts(Second)), static issue => issue.Check == "Logic");

        string? Latch(SimulationPackage title)
        {
            ScriptVocabulary vocabulary = title.Runtime.CreateScriptVocabulary();
            TaskCatalogue catalogue = TaskCatalogue.Build(document.Declarations.Values, vocabulary);
            MissionGraph graph = MissionGraph.Build(document, catalogue, vocabulary, title.Authoring.Dialect);
            return Assert.Single(graph.TaskNodes).LatchCondition;
        }
    }

    /// <summary>A local player can start at the sequel's multiplayer spawn only on the correct team.</summary>
    [Fact]
    public void Multiplayer_spawn_is_valid_only_for_a_title_that_uses_it()
    {
        MissionDocument document = MissionDocument.Read(QscParser.ParseScript("""
            Task_DeclareParameters("HumanPlayer", "Position", "ObjectPos");
            Task_DeclareParameters("SpawnArea", "Team", "Int32");
            Task_New(1, "SpawnArea", "start", 0, Task_New(2, "SpawnPoint", "entry"));
            """, QvmProgram.Igi2Version));
        Assert.Contains(MissionValidator.Validate(document, Facts(First)), static i => i.Check == "Structure");
        Assert.DoesNotContain(MissionValidator.Validate(document, Facts(Second)), static i => i.Check == "Structure");
        document.RootTasks.Single().FindParameter("Team")!.SetNumbers([1]);
        Assert.Contains(MissionValidator.Validate(document, Facts(Second)), static i => i.Check == "Structure");
    }

    /// <summary>Fields and descriptions for network objectives come from the active game.</summary>
    [Fact]
    public void Switching_titles_rebuilds_exported_fields()
    {
        TaskDeclaration task = new("Network_Objective", []);
        Assert.Empty(TaskCatalogue.Describe(task, First.Runtime.CreateScriptVocabulary()).Outputs);
        Assert.Contains(TaskCatalogue.Describe(task, Second.Runtime.CreateScriptVocabulary()).Outputs, static p => p.Name == "isObjectiveComplete");
        Assert.Empty(TaskCatalogue.Describe(task, First.Runtime.CreateScriptVocabulary()).Outputs);
    }

    private static ScriptMissionFacts Facts(SimulationPackage game) => new(game.Authoring, game.Runtime.CreateScriptVocabulary());
}
