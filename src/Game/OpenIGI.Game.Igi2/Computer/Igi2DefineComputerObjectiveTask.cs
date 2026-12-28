using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Flow;

namespace OpenIGI.Game.Igi2.Computer;

/// <summary>
/// A level's objectives as the map computer lists them, I.G.I. 2's <c>DefineComputerObjective</c> (definecomputerobjective.c): up to
/// eight, each a text, the objective whose highlights it points to, and the expressions that complete and fail it.
/// </summary>
/// <remarks>
/// <c>DefineComputerObjective_RunHandler</c>: while its <c>Objectives Valid</c> expression does not hold it becomes the set aside;
/// otherwise it is the set in force and each objective's complete and failed flags are its expressions' values, truncated to a
/// byte; an objective with no expression is neither.
/// </remarks>
[DerivedScriptParameters]
public sealed partial class Igi2DefineComputerObjectiveTask : ComputerObjectiveBindings
{
    /// <summary>The script name level data instantiates this type under.</summary>
    public new const string TypeName = ComputerObjectiveBindings.TypeName;

    /// <summary>The objectives a set holds.</summary>
    public const int Count = 8;

    /// <summary>Initializes a new instance of the <see cref="Igi2DefineComputerObjectiveTask"/> class.</summary>
    public Igi2DefineComputerObjectiveTask()
        : base(Count)
    {
    }

    /// <summary>Gets or sets the computer that shows the definition in force.</summary>
    public Igi2Computer? Computer { get; set; }

    /// <summary>Gets or sets the text resource of objective 7.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 7 Text Resource")]
    public string Text7 { get => Objectives[6].TextResource; set => Objectives[6].TextResource = value; }

    /// <summary>Gets or sets the objective number whose highlights objective 7 points to.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 7 Link To Position")]
    public int Link7 { get => Objectives[6].LinkToPosition; set => Objectives[6].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes objective 7.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 7 Complete Expression")]
    public string Complete7 { get => Objectives[6].CompleteExpression; set => Objectives[6].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails objective 7.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 7 Failed Expression")]
    public string Failed7 { get => Objectives[6].FailedExpression; set => Objectives[6].FailedExpression = value; }

    /// <summary>Gets or sets the text resource of objective 8.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 8 Text Resource")]
    public string Text8 { get => Objectives[7].TextResource; set => Objectives[7].TextResource = value; }

    /// <summary>Gets or sets the objective number whose highlights objective 8 points to.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 8 Link To Position")]
    public int Link8 { get => Objectives[7].LinkToPosition; set => Objectives[7].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes objective 8.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 8 Complete Expression")]
    public string Complete8 { get => Objectives[7].CompleteExpression; set => Objectives[7].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails objective 8.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 8 Failed Expression")]
    public string Failed8 { get => Objectives[7].FailedExpression; set => Objectives[7].FailedExpression = value; }

    /// <inheritdoc/>
    protected override void OnValid() => Computer?.Objectives = this;

    /// <inheritdoc/>
    /// <remarks>A definition that does not hold is the computer's inactive one.</remarks>
    protected override void OnNotValid() => Computer?.InactiveObjectives = this;
}
