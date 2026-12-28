using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Tasks;
using OpenIGI.Game.Ai;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

public sealed class TaskGeometryTests
{
    [Fact]
    public void Positions_use_the_live_id_binding_and_stay_within_the_requested_subtree()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        TaskType branch = types.Register<ContainerTask>("Branch");
        GameTask level = tree.New(tree.Root, branch);
        GameTask preview = tree.New(tree.Root, branch);
        GameTask model = tree.New(level, types.Register<PlacedModel>("Model"));
        Assert.True(tree.TryBindId(21, model));

        Assert.Same(model, model.FindInSubtree(21));
        Assert.False(TaskGeometry.TryFindPosition(preview, 21, out _));
        Assert.False(TaskGeometry.TryFindValue(preview, 21, "Position", out _));
        Assert.True(TaskGeometry.TryFindPosition(level, 21, out Vector3d origin));
        Assert.Equal(default, origin);
        Assert.True(TaskGeometry.TryFindValue(level, 21, "Position", out object? raw));
        Assert.Equal(new Vector3d(4, 5, 6), Assert.IsType<Vector3d>(raw));

        Assert.True(tree.TryBindId(33, model));
        Assert.Null(level.FindInSubtree(21));
        Assert.Same(model, level.FindInSubtree(33));
        Assert.Null(preview.FindInSubtree(GameTask.NoId));
        Assert.Null(new ContainerTask().FindInSubtree(33));
    }

    [Fact]
    public void Data_only_positions_and_patrol_steps_survive_late_registration()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        TaskType path = types.Declare(AiTaskTypes.PatrolPath, []);
        TaskType step = types.Declare(AiTaskTypes.PatrolPathCommand,
            [new(AiPatrolCommand.KindParameter, ScriptParamType.Int32), new(AiPatrolCommand.OperandParameter, ScriptParamType.Int32)]);
        TaskType marker = types.Declare("Destination", [new("Position", ScriptParamType.ObjectPos)]);
        GameTask route = tree.New(tree.Root, path);
        Assert.True(tree.TryBindId(12, route));
        var target = Assert.IsType<DeclaredTask>(tree.New(route, marker));
        target.Assign(new Dictionary<string, object?> { ["Position"] = new Vector3d(7, 8, 9) });
        Assert.True(tree.TryBindId(45, target));
        var command = Assert.IsType<DeclaredTask>(tree.New(route, step));
        command.Assign(new Dictionary<string, object?>
        {
            [AiPatrolCommand.KindParameter] = (int)AiPatrolCommandKind.WalkTo,
            [AiPatrolCommand.OperandParameter] = 45,
        });

        types.Register<PatrolPathCommandTask>(AiTaskTypes.PatrolPathCommand);
        var end = Assert.IsType<PatrolPathCommandTask>(tree.New(route, step));
        end.Command = (int)AiPatrolCommandKind.End;
        AiPatrolPath patrol = Assert.Single(AiPatrolPathRegistry.Build(route).Paths);
        Assert.Equal(12, patrol.Id);
        Assert.Equal(1, patrol.EndIndex);
        Assert.Equal(AiPatrolCommandKind.WalkTo, patrol.Commands[0].Kind);
        Assert.Equal(45, patrol.Commands[0].Operand);
        Assert.Equal(new Vector3d(7, 8, 9), TaskGeometry.FindPosition(route, patrol.Commands[0].Operand));
    }

    private sealed class PlacedModel : GameTask
    {
        public override bool TryGetScriptValue(string name, out object? value)
        {
            value = name switch
            {
                "Graph position" => default(Vector3d),
                "Position" => new Vector3d(4, 5, 6),
                _ => null,
            };
            return value is not null;
        }
    }
}
