using OpenIGI.Core.Diagnostics;
using OpenIGI.Editor.Core.Commands;
using OpenIGI.Editor.Core.Missions;
using OpenIGI.Editor.Core.Projects;
using OpenIGI.Scripting.Qsc;
using OpenIGI.Scripting.Qvm;
using Xunit;

namespace OpenIGI.Editor.Tests;

/// <summary>Copies of unsaved work: the last few kept, the newest offered only when newer than the save, cleared by saving.</summary>
public sealed class MissionAutosaveTests
{
    /// <summary>An interrupted session preserves its dirty document outside the project. A discard stays discarded.</summary>
    [Theory]
    [InlineData(QvmProgram.IgiVersion, "igi1")]
    [InlineData(QvmProgram.Igi2Version, "igi2")]
    public void Interruptions_and_explicit_discards_are_distinct(int version, string title)
    {
        const string Mission = "missions/location0/level1/objects.qvm";
        const string Script = """
            Task_DeclareParameters("EditRigidObj", "Position", "ObjectPos");
            Task_New(1, "EditRigidObj", "Crate", 0, 0, 0);
            """;
        DirectoryInfo temp = Directory.CreateTempSubdirectory("openigi-recovery-");
        try
        {
            MissionDocument document = MissionDocument.Read(QscParser.ParseScript(Script, version));
            MissionTask task = Assert.Single(document.EnumerateTasks());
            byte[] baseline = document.ToImage();
            string project = Path.Combine(temp.FullName, "objects.qvm");
            File.WriteAllBytes(project, baseline);
            File.SetLastWriteTimeUtc(project, DateTime.UtcNow.AddMinutes(-1));
            EditHistory history = new();
            MissionAutosave copies = new(Path.Combine(temp.FullName, "autosave"), title);
            MissionRecovery recovery = new(copies, Mission, document, baseline, history, NullLogger.Instance);
            history.Changed += recovery.OnEdit;
            history.Execute(new DelegateCommand("Surface choice", static () => { }, static () => { }));
            recovery.Capture();
            Assert.Empty(copies.Copies(Mission));

            history.Execute(SetParameterCommand.Numbers(document, task, "Position", [10, 0, 0]));
            recovery.Capture();
            recovery.Capture();
            string file = Assert.Single(copies.Copies(Mission));
            Assert.Equal(file, recovery.Unsaved(project)?.File);
            Assert.Equal(document.ToImage(), File.ReadAllBytes(file));
            Assert.Equal(baseline, File.ReadAllBytes(project));

            recovery.Discard();
            recovery.Capture();
            Assert.Empty(copies.Copies(Mission));
            Assert.True(history.IsDirty);

            history.Execute(SetParameterCommand.Numbers(document, task, "Position", [20, 0, 0]));
            recovery.Capture();
            Assert.Equal(document.ToImage(), File.ReadAllBytes(Assert.Single(copies.Copies(Mission))));
            history.MarkSaved();
            recovery.Saved(document.ToImage());
            history.Execute(new DelegateCommand("Terrain", static () => { }, static () => { }));
            recovery.Capture();
            Assert.Empty(copies.Copies(Mission));
            Assert.Equal(baseline, File.ReadAllBytes(project));
        }
        finally
        {
            temp.Delete(recursive: true);
        }
    }

    /// <summary>Six copies keep five, the newest first; one newer than the save is unsaved work, none is after a later save.</summary>
    [Fact]
    public void Copies_are_kept_and_offered_after_the_save()
    {
        string folder = Path.Combine(Path.GetTempPath(), "openigi-autosave-" + Guid.NewGuid().ToString("N"));
        try
        {
            MissionAutosave autosave = new(folder, "igi1");
            const string Mission = "missions/location0/level1/objects.qvm";
            DateTime start = new(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
            for (int i = 0; i < 6; i++)
            {
                autosave.Write(Mission, [(byte)i], start.AddMinutes(3 * i));
            }

            IReadOnlyList<string> copies = autosave.Copies(Mission);
            Assert.Equal(MissionAutosave.Kept, copies.Count);
            Assert.Equal([5], File.ReadAllBytes(copies[0]));

            (string file, DateTime taken) = autosave.Unsaved(Mission, start.AddMinutes(4))!.Value;
            Assert.Equal(copies[0], file);
            Assert.Equal(start.AddMinutes(15), taken);
            Assert.Null(autosave.Unsaved(Mission, start.AddMinutes(20)));
            Assert.Empty(autosave.Copies("missions/location0/level2/objects.qvm"));

            autosave.Clear(Mission);
            Assert.Empty(autosave.Copies(Mission));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
