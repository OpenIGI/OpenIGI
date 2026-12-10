using System.Text.Json.Nodes;
using OpenIGI.Editor.Automation.Director;
using OpenIGI.Mcp;
using Xunit;

namespace OpenIGI.Editor.Tests;

public sealed class DirectorTests
{
    [Fact]
    public async Task A_request_runs_the_tools_asked_for_and_sends_their_results_back()
    {
        ScriptedProvider provider = new(
            new AssistantReply("Placing a tower.", [new AssistantToolCall("c1", "asset_build", new JsonObject { ["kind"] = "tower" })]),
            new AssistantReply("Done: one tower.", []));
        RecordingTools tools = new();
        DirectorSession director = new(provider, tools, "be brief");
        TaskCompletionSource idle = new(TaskCreationOptions.RunContinuationsAsynchronously);
        director.Changed += () =>
        {
            if (!director.IsBusy && director.Entries.Count > 1)
            {
                idle.TrySetResult();
            }
        };

        Assert.True(director.Ask("Build a watchtower"));
        await idle.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["asset_build"], tools.Called);
        AssistantToolResult result = Assert.Single(Assert.Single(provider.Results));
        Assert.Equal("c1", result.Id);
        Assert.Equal(
            [DirectorRole.User, DirectorRole.Assistant, DirectorRole.Tool, DirectorRole.Assistant],
            director.Entries.Select(static e => e.Role));
        Assert.Equal("be brief", provider.Instructions);
    }

    private sealed class ScriptedProvider(params AssistantReply[] replies) : IAssistantProvider, IAssistantConversation
    {
        private int _next;

        public string Name => "scripted";

        public string? Instructions { get; private set; }

        public List<IReadOnlyList<AssistantToolResult>> Results { get; } = [];

        public IAssistantConversation Start(string instructions, IReadOnlyList<McpTool> tools)
        {
            Instructions = instructions;
            return this;
        }

        public void AddUser(string text, IReadOnlyList<ReadOnlyMemory<byte>> images)
        {
        }

        public void AddResults(IReadOnlyList<AssistantToolResult> results) => Results.Add(results);

        public Task<AssistantReply> NextAsync(CancellationToken cancellation) => Task.FromResult(replies[_next++]);
    }

    private sealed class RecordingTools : IMcpToolSource
    {
        public List<string> Called { get; } = [];

        public IReadOnlyList<McpTool> ListTools() => [new McpTool("asset_build", "Makes a model.", new JsonObject { ["type"] = "object" })];

        public Task<McpToolResult> CallToolAsync(string name, JsonObject arguments, CancellationToken cancellation)
        {
            Called.Add(name);
            return Task.FromResult(McpToolResult.FromText("Made tower as ga001_0001."));
        }
    }
}
