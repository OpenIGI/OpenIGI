using System.Globalization;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Flow;
using OpenIGI.Game.Igi2.Computer;
using OpenIGI.Game.World;
using OpenIGI.Scripting.Qvm;
using OpenIGI.Scripting.Runtime;
using Xunit;

namespace OpenIGI.Simulation.Tests;

public sealed class ComputerObjectiveBindingTests
{
    [Fact]
    public void The_first_game_stops_after_six_rows()
    {
        var task = Bind<Igi1DefineComputerObjectiveTask>(Igi1DefineComputerObjectiveTask.TypeName, 6);
        Assert.False(task.TrySetScriptValue("Objective 7 Text Resource", "outside"));
        Assert.False(task.TryGetScriptValue("Objective 7 Text Resource", out _));
        Assert.Equal("failed6", task.Failed6);
    }

    [Fact]
    public void The_sequel_appends_two_rows_after_the_same_six()
    {
        var task = Bind<Igi2DefineComputerObjectiveTask>(Igi2DefineComputerObjectiveTask.TypeName, 8);
        Assert.Equal("failed6", task.Failed6);
        Assert.Equal("text7", task.Text7);
        Assert.Equal("failed8", task.Failed8);
        Assert.False(task.TrySetScriptValue("Objective 9 Text Resource", "outside"));
    }

    private static T Bind<T>(string name, int rows)
        where T : DefineComputerObjectiveTask, new()
    {
        Assert.Equal("DefineComputerObjective", name);
        TaskTypeRegistry types = new();
        TaskType type = types.Register<T>(name);
        types.Register<ContainerTask>("Container");
        TaskTree tree = new(types);
        NativeRegistry natives = new();
        TaskScriptCommands commands = new(tree, new ScriptVarRegistry(natives));
        commands.Register(natives);

        List<TaskParameter> expected = [new("Objectives Valid", ScriptParamType.VarString)];
        List<QvmExpression> arguments =
        [
            QvmExpression.Int(-1), QvmExpression.Text(name), QvmExpression.Text("list"), QvmExpression.Text("valid"),
        ];
        for (int row = 1; row <= rows; row++)
        {
            string n = row.ToString(CultureInfo.InvariantCulture);
            expected.Add(new($"Objective {n} Text Resource", ScriptParamType.String32));
            expected.Add(new($"Objective {n} Link To Position", ScriptParamType.Int32));
            expected.Add(new($"Objective {n} Complete Expression", ScriptParamType.VarString));
            expected.Add(new($"Objective {n} Failed Expression", ScriptParamType.VarString));
            arguments.Add(QvmExpression.Text($"text{n}"));
            arguments.Add(QvmExpression.Int(100 + row));
            arguments.Add(QvmExpression.Text($"complete{n}"));
            arguments.Add(QvmExpression.Text($"failed{n}"));
        }

        Assert.Equal(expected, type.Parameters);
        arguments.Add(QvmExpression.Call("Task_New", QvmExpression.Int(-1), QvmExpression.Text("Container"), QvmExpression.Text("after")));
        QvmProgram program = QvmProgram.Read(QvmExpression.BuildProgram(QvmExpression.Call("Task_New", arguments)));
        Assert.Equal(QvmError.None, new QvmInterpreter(program, natives).Run());
        T task = Assert.IsType<T>(Assert.Single(tree.Root.Children));
        Assert.Equal("after", Assert.Single(task.Children).Label);
        Assert.Equal("valid", task.ValidExpression);
        Assert.Equal(rows, task.Objectives.Count);
        for (int row = 1; row <= rows; row++)
        {
            string n = row.ToString(CultureInfo.InvariantCulture);
            ComputerObjective objective = task.Objectives[row - 1];
            Assert.Equal($"text{n}", objective.TextResource);
            Assert.Equal(100 + row, objective.LinkToPosition);
            Assert.Equal($"complete{n}", objective.CompleteExpression);
            Assert.Equal($"failed{n}", objective.FailedExpression);

            string link = $"Objective {n} Link To Position";
            Assert.True(task.TryGetScriptValue(link, out int position));
            Assert.Equal(100 + row, position);
            Assert.True(task.TrySetScriptValue(link, 200 + row));
            Assert.Equal(200 + row, objective.LinkToPosition);
        }

        return task;
    }
}
