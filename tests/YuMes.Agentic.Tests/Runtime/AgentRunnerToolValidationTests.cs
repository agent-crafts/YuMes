using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Core;
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Tests.Runtime;

public sealed class AgentRunnerToolValidationTests
{
    private static FunctionDefinition Create(string name = "get_team", string description = "Read team")
        => new(name, description, (Func<string>)(() => "team"));

    private static Task RunAsync(params ToolDefinition[] tools)
        => RunCoreAsync("test-api-key", tools);

    private static async Task RunCoreAsync(string? apiKey, IReadOnlyList<ToolDefinition> tools)
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options => options.UseOpenAI(apiKey, "test-model"));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = new AgentRunRequest { Agent = new AgentDefinition("Atlas", "Plan work"), Input = "Plan a task", Tools = tools };

        await runtime.RunAsync(request);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("get team")]
    [InlineData("get.team")]
    public async Task RunAsync_InvalidToolName_RejectsBeforeRemoteToolInitialization(string name)
        => await Assert.ThrowsAnyAsync<ArgumentException>(() => RunAsync(Create(name)));

    [Fact]
    public async Task RunAsync_BlankDescription_RejectsBeforeRemoteToolInitialization()
        => await Assert.ThrowsAnyAsync<ArgumentException>(() => RunAsync(Create(description: " ")));

    [Fact]
    public async Task RunAsync_DuplicateNames_RejectsBeforeRemoteToolInitialization()
        => await Assert.ThrowsAsync<ArgumentException>(() => RunAsync(Create(), Create("GET_TEAM")));

    [Fact]
    public async Task RunAsync_UnsupportedType_RejectsBeforeRemoteToolInitialization()
        => await Assert.ThrowsAsync<NotSupportedException>(() => RunAsync(new UnsupportedTool()));

    [Fact]
    public async Task RunAsync_NullHandler_RejectsBeforeRemoteToolInitialization()
        => await Assert.ThrowsAsync<ArgumentNullException>(() => RunAsync(
            new FunctionDefinition("get_team", "Read team", null!)));

    [Fact]
    public async Task RunAsync_ValidTool_DoesNotInvokeDuringResolution()
    {
        var calls = 0;
        Func<string> handler = () => { calls++; return "team"; };

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => RunCoreAsync(
            null,
            [new FunctionDefinition("get_team", "Read team", handler)]));

        Assert.Equal("OpenAI API key is not configured.", error.Message);
        Assert.Equal(0, calls);
    }

    private sealed record UnsupportedTool() : ToolDefinition("unsupported", "Unsupported tool");
}
