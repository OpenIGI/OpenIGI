using OpenIGI.Core.Diagnostics;
using OpenIGI.Engine.Tasks;
using Xunit;

namespace OpenIGI.Engine.Tests.Tasks;

/// <summary>A schema lookup must survive handler replacements and keep the original tree order.</summary>
public sealed class ScriptRecordTests
{
    [Fact]
    public void Invalid_late_bindings_leave_the_schema_and_existing_handler_intact()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        TaskType key = types.Declare("Key", [new("Offset", ScriptParamType.ObjectPos)]);
        TaskType child = types.Register<ContainerTask>("Derived", key);

        Assert.Throws<InvalidOperationException>(() => types.Register<ContainerTask>("Key", child));
        Assert.Throws<EngineFatalException>(() => types.Register<ScalarTask>("Key"));
        Assert.True(key.IsDeclarationOnly);
        Assert.Same(key, types.Get("Key"));
        Assert.Same(key, child.Parent);
        Assert.Equal(ScriptParamType.ObjectPos, Assert.Single(key.Parameters).Type);

        types.RegisterDeclared<CustomRecord>("Key");
        Assert.Throws<EngineFatalException>(() => types.Replace<ScalarTask>("Key"));
        GameTask record = tree.New(tree.Root, key);
        Assert.IsType<CustomRecord>(record);
        Assert.Equal(ScriptParamType.ObjectPos, Assert.Single(key.Parameters).Type);
    }

    private sealed class CustomRecord : DeclaredTask;

    private sealed class ScalarTask : GameTask
    {
        protected override IReadOnlyList<TaskParameter> ScriptParameters => [new("Offset", ScriptParamType.Real32)];
    }

    [Fact]
    public void Schema_queries_distinguish_records_with_one_handler_and_preserve_scope()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        TaskType key = types.Register<ContainerTask>("Key");
        TaskType other = types.Register<ContainerTask>("key");
        GameTask root = tree.New(tree.Root, key);
        GameTask first = tree.New(root, key);
        GameTask unrelated = tree.New(root, other);
        GameTask nested = tree.New(unrelated, key);
        GameTask last = tree.New(root, key);

        Assert.Equal([first, last], root.ChildrenOfType("Key"));
        Assert.Equal([first, nested, last], root.DescendantsOfType("Key"));
        Assert.Equal([root, first, nested, last], root.DescendantsOfType("Key", includeSelf: true));
        Assert.Same(unrelated, Assert.Single(root.DescendantsOfType("key")));
        Assert.Empty(root.DescendantsOfType("Missing"));
    }

    [Fact]
    public void Declarations_see_the_same_schema_before_and_after_a_handler_is_registered()
    {
        TaskTypeRegistry types = new();
        TaskTree tree = new(types);
        TaskType key = types.Declare("Key", []);
        TaskType child = types.Register<ContainerTask>("Derived", key);
        GameTask original = tree.New(tree.Root, key);
        types.Register<ContainerTask>("Key");
        GameTask replacement = tree.New(tree.Root, types.Get("Key"));
        Assert.IsType<ContainerTask>(replacement);
        Assert.Same(original.Type, replacement.Type);
        Assert.Same(child.Parent, replacement.Type);
        Assert.All(types.Types, type => Assert.Same(type, types.Types[type.Id]));
        Assert.Equal([original, replacement], tree.Root.ChildrenOfType("Key"));
    }
}
