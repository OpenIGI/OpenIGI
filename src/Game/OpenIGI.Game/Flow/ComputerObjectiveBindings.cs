using OpenIGI.Engine.Tasks;

namespace OpenIGI.Game.Flow;

/// <inheritdoc/>
/// <remarks>
/// Both games bind the validity expression and the first six rows in this order. A longer definition appends
/// its rows with <see cref="DerivedScriptParametersAttribute"/>. Shorter custom definitions can still derive
/// from <see cref="DefineComputerObjectiveTask"/> and supply their own layout.
/// </remarks>
public abstract partial class ComputerObjectiveBindings : DefineComputerObjectiveTask
{
    /// <summary>The script type shared by the two objective layouts.</summary>
    protected const string TypeName = "DefineComputerObjective";

    /// <summary>The number of objective rows common to both games.</summary>
    protected const int CommonRows = 6;

    /// <summary>Allocates the rows for the entire definition, including any title-specific rows.</summary>
    /// <param name="rows">The number of rows in this layout.</param>
    protected ComputerObjectiveBindings(int rows)
        : base(rows)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(rows, CommonRows);
    }

    /// <summary>Gets or sets the expression that makes this set of objectives active.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objectives Valid")]
    public override string ValidExpression { get; set; } = string.Empty;

    /// <summary>Gets or sets row 1's text resource.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 1 Text Resource")]
    public string Text1 { get => Objectives[0].TextResource; set => Objectives[0].TextResource = value; }

    /// <summary>Gets or sets row 1's map link, a task ID in Project I.G.I. or a highlight number in I.G.I. 2.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 1 Link To Position")]
    public int Link1 { get => Objectives[0].LinkToPosition; set => Objectives[0].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes row 1.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 1 Complete Expression")]
    public string Complete1 { get => Objectives[0].CompleteExpression; set => Objectives[0].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails row 1.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 1 Failed Expression")]
    public string Failed1 { get => Objectives[0].FailedExpression; set => Objectives[0].FailedExpression = value; }

    /// <summary>Gets or sets row 2's text resource.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 2 Text Resource")]
    public string Text2 { get => Objectives[1].TextResource; set => Objectives[1].TextResource = value; }

    /// <summary>Gets or sets row 2's map link, a task ID in Project I.G.I. or a highlight number in I.G.I. 2.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 2 Link To Position")]
    public int Link2 { get => Objectives[1].LinkToPosition; set => Objectives[1].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes row 2.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 2 Complete Expression")]
    public string Complete2 { get => Objectives[1].CompleteExpression; set => Objectives[1].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails row 2.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 2 Failed Expression")]
    public string Failed2 { get => Objectives[1].FailedExpression; set => Objectives[1].FailedExpression = value; }

    /// <summary>Gets or sets row 3's text resource.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 3 Text Resource")]
    public string Text3 { get => Objectives[2].TextResource; set => Objectives[2].TextResource = value; }

    /// <summary>Gets or sets row 3's map link, a task ID in Project I.G.I. or a highlight number in I.G.I. 2.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 3 Link To Position")]
    public int Link3 { get => Objectives[2].LinkToPosition; set => Objectives[2].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes row 3.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 3 Complete Expression")]
    public string Complete3 { get => Objectives[2].CompleteExpression; set => Objectives[2].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails row 3.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 3 Failed Expression")]
    public string Failed3 { get => Objectives[2].FailedExpression; set => Objectives[2].FailedExpression = value; }

    /// <summary>Gets or sets row 4's text resource.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 4 Text Resource")]
    public string Text4 { get => Objectives[3].TextResource; set => Objectives[3].TextResource = value; }

    /// <summary>Gets or sets row 4's map link, a task ID in Project I.G.I. or a highlight number in I.G.I. 2.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 4 Link To Position")]
    public int Link4 { get => Objectives[3].LinkToPosition; set => Objectives[3].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes row 4.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 4 Complete Expression")]
    public string Complete4 { get => Objectives[3].CompleteExpression; set => Objectives[3].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails row 4.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 4 Failed Expression")]
    public string Failed4 { get => Objectives[3].FailedExpression; set => Objectives[3].FailedExpression = value; }

    /// <summary>Gets or sets row 5's text resource.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 5 Text Resource")]
    public string Text5 { get => Objectives[4].TextResource; set => Objectives[4].TextResource = value; }

    /// <summary>Gets or sets row 5's map link, a task ID in Project I.G.I. or a highlight number in I.G.I. 2.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 5 Link To Position")]
    public int Link5 { get => Objectives[4].LinkToPosition; set => Objectives[4].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes row 5.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 5 Complete Expression")]
    public string Complete5 { get => Objectives[4].CompleteExpression; set => Objectives[4].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails row 5.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 5 Failed Expression")]
    public string Failed5 { get => Objectives[4].FailedExpression; set => Objectives[4].FailedExpression = value; }

    /// <summary>Gets or sets row 6's text resource.</summary>
    [ScriptParam(ScriptParamType.String32, "Objective 6 Text Resource")]
    public string Text6 { get => Objectives[5].TextResource; set => Objectives[5].TextResource = value; }

    /// <summary>Gets or sets row 6's map link, a task ID in Project I.G.I. or a highlight number in I.G.I. 2.</summary>
    [ScriptParam(ScriptParamType.Int32, "Objective 6 Link To Position")]
    public int Link6 { get => Objectives[5].LinkToPosition; set => Objectives[5].LinkToPosition = value; }

    /// <summary>Gets or sets the expression that completes row 6.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 6 Complete Expression")]
    public string Complete6 { get => Objectives[5].CompleteExpression; set => Objectives[5].CompleteExpression = value; }

    /// <summary>Gets or sets the expression that fails row 6.</summary>
    [ScriptParam(ScriptParamType.VarString, "Objective 6 Failed Expression")]
    public string Failed6 { get => Objectives[5].FailedExpression; set => Objectives[5].FailedExpression = value; }
}
