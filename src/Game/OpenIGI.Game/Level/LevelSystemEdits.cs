namespace OpenIGI.Game.Level;

/// <summary>
/// Changes to a title's level systems, gathered before any level is brought up and applied to each level's list as it is made.
/// </summary>
/// <remarks>
/// A session publishes one of these as a service; the title that brings a level up asks for it and runs every edit made
/// for its build type and every shared edit over a fresh list of its systems, in registration order. A shared
/// edit only runs on lists where the title has identified the corresponding setup step.
/// </remarks>
public sealed class LevelSystemEdits
{
    private readonly List<IEdit> _edits = [];

    /// <summary>Gets the number of edits.</summary>
    public int Count => _edits.Count;

    /// <summary>Adds an edit to the systems of every level brought up with builds of a type.</summary>
    /// <typeparam name="TBuild">The title's build type.</typeparam>
    /// <param name="edit">The edit.</param>
    /// <returns>This instance.</returns>
    public LevelSystemEdits Add<TBuild>(Action<LevelSystems<TBuild>> edit)
        where TBuild : LevelBuild
    {
        ArgumentNullException.ThrowIfNull(edit);
        _edits.Add(new BuildEdit<TBuild>(edit));
        return this;
    }

    /// <summary>Inserts a shared system before the AI setup step identified by each title.</summary>
    /// <param name="system">The system to run in both games.</param>
    /// <returns>This instance.</returns>
    public LevelSystemEdits BeforeAI(ILevelSystem<LevelBuild> system)
    {
        ArgumentNullException.ThrowIfNull(system);
        _edits.Add(new BeforeAiEdit(system));
        return this;
    }

    /// <summary>Runs the applicable edits over a list of systems in the order they were added.</summary>
    /// <typeparam name="TBuild">The title's build type.</typeparam>
    /// <param name="systems">The list, which is edited in place.</param>
    /// <returns>The same list.</returns>
    public LevelSystems<TBuild> Apply<TBuild>(LevelSystems<TBuild> systems)
        where TBuild : LevelBuild
    {
        ArgumentNullException.ThrowIfNull(systems);
        foreach (IEdit edit in _edits)
        {
            edit.Apply(systems);
        }

        return systems;
    }

    private interface IEdit
    {
        void Apply<TBuild>(LevelSystems<TBuild> systems) where TBuild : LevelBuild;
    }

    private sealed class BuildEdit<T>(Action<LevelSystems<T>> edit) : IEdit where T : LevelBuild
    {
        public void Apply<TBuild>(LevelSystems<TBuild> systems) where TBuild : LevelBuild
        {
            if (systems is LevelSystems<T> matching)
            {
                edit(matching);
            }
        }
    }

    private sealed class BeforeAiEdit(ILevelSystem<LevelBuild> system) : IEdit
    {
        public void Apply<TBuild>(LevelSystems<TBuild> systems) where TBuild : LevelBuild
        {
            if (systems.AiSetup is { } name)
            {
                systems.InsertBefore(name, system);
            }
        }
    }
}
