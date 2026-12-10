using OpenIGI.Editor.Core.Commands;

namespace OpenIGI.Editor.Automation;

/// <summary>Files the project carries in place of the game's, written as undoable steps.</summary>
internal static class ProjectFiles
{
    /// <summary>Writes (or, with null bytes, takes away) the project's copies of game files, as one step of the current call.</summary>
    /// <param name="context">The context.</param>
    /// <param name="files">Each file's path relative to the installation, and its bytes or null.</param>
    /// <param name="name">The step's name.</param>
    /// <exception cref="ToolException">This host keeps no project.</exception>
    public static void Write(AutomationContext context, IReadOnlyList<(string Path, byte[]? Bytes)> files, string name)
    {
        List<IEditorCommand> steps = [];
        foreach ((string path, byte[]? bytes) in files)
        {
            byte[]? before = context.Session.ReadGameFile(path);
            if (!context.Session.WriteProjectFile(path, bytes))
            {
                throw new ToolException("This host keeps no project to write files into.");
            }

            steps.Add(new FileCommand(context.Session, path, before, bytes));
        }

        context.History.Record(new CompositeCommand(name, steps));
    }

    // A project file written or taken away, as a step: its bytes before and after.
    private sealed class FileCommand(IAutomationSession session, string path, byte[]? before, byte[]? after) : IEditorCommand
    {
        public string Name => path;

        public void Apply() => session.WriteProjectFile(path, after);

        public void Undo() => session.WriteProjectFile(path, before);
    }
}
