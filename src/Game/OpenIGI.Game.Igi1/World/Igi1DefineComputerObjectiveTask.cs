using OpenIGI.Game.Flow;

namespace OpenIGI.Game.World;

/// <summary>Project I.G.I.'s six-row <c>DefineComputerObjective</c> task.</summary>
/// <remarks>
/// The parameter list is <c>ComputerObjective_Open</c>'s: the <c>Objectives Valid</c> slot, then for each row its text
/// resource, the task it points to, and its complete and failed slots.
/// </remarks>
public sealed class Igi1DefineComputerObjectiveTask : ComputerObjectiveBindings
{
    /// <summary>The script name level data instantiates this type under.</summary>
    public new const string TypeName = ComputerObjectiveBindings.TypeName;

    /// <summary>The number of rows in a Project I.G.I. definition.</summary>
    public const int Count = CommonRows;

    /// <summary>Initializes a new instance of the <see cref="Igi1DefineComputerObjectiveTask"/> class.</summary>
    public Igi1DefineComputerObjectiveTask()
        : base(Count)
    {
    }
}
