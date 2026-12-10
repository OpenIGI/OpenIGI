using OpenIGI.Engine.Tasks;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Presentation.Tests;

/// <summary>Levels with weather, built from script or loaded from the game's data, for the weather's tests.</summary>
internal static class WeatherLevels
{
    private static TaskType DeclareRainEffect(TaskTypeRegistry types) => types.Declare("RainEffect", [
        new TaskParameter("Is Rain", ScriptParamType.VarString),
        new TaskParameter("Traceline start", ScriptParamType.Real32),
        new TaskParameter("Traceline end", ScriptParamType.Real32),
        new TaskParameter("Is Active", ScriptParamType.VarString),
        new TaskParameter("Rain Alpha", ScriptParamType.Real32),
    ]);

    /// <summary>
    /// Builds a task tree by running a script of <c>Task_New</c> calls, mirroring how level data builds
    /// a mission: types are registered, parameters are parsed positionally, and the resulting tree's
    /// tasks carry their bound values. Declared tasks (no backing class) populate <c>_values</c> this way,
    /// which is exactly how a level's <c>RainEffect</c> is authored.
    /// </summary>
    public static TaskTree Build(params QvmExpression[] statements)
    {
        NativeRegistry natives = new();
        TaskTypeRegistry types = new();
        EngineTaskTypes.Register(types);
        DeclareRainEffect(types);

        TaskTree tree = new(types);
        ScriptVarRegistry variables = new(natives);
        TaskScriptCommands commands = new(tree, variables);
        commands.Register(natives);
        natives.RegisterConstant("TRUE", 1);
        natives.RegisterConstant("FALSE", 0);

        QvmProgram program = QvmProgram.Read(QvmExpression.BuildProgram(statements));
        QvmInterpreter interpreter = new(program, natives);
        Assert.Equal(QvmError.None, interpreter.Run());

        return tree;
    }

    public static QvmExpression RainEffect(
        string isRain, float start, float end, string isActive, float alpha) => QvmExpression.Call(
        "Task_New",
        QvmExpression.Int(-1),
        QvmExpression.Text("RainEffect"),
        QvmExpression.Text("Rain"),
        QvmExpression.Text(isRain),
        QvmExpression.Real(start),
        QvmExpression.Real(end),
        QvmExpression.Text(isActive),
        QvmExpression.Real(alpha));

    public static TaskTree Load(string path)
    {
        NativeRegistry natives = new();
        TaskTypeRegistry types = new();
        EngineTaskTypes.Register(types);

        TaskTree tree = new(types);
        ScriptVarRegistry variables = new(natives);
        TaskScriptCommands commands = new(tree, variables);
        commands.Register(natives);
        natives.RegisterConstant("TRUE", 1);
        natives.RegisterConstant("FALSE", 0);

        QvmProgram program = QvmProgram.Read(File.ReadAllBytes(path));
        QvmInterpreter interpreter = new(program, natives);
        Assert.Equal(QvmError.None, interpreter.Run());
        return tree;
    }
}
