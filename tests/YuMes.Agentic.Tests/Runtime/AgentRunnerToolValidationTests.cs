using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Core;
using YuMes.Agentic.Providers;
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Tests.Runtime;

public sealed class AgentRunnerToolValidationTests
{
    private static FunctionDefinition Create(string name = "get_team", string description = "Read team")
        => new(name, description, (Func<string>)(() => "team"));

    private static Task<AgentRunResponse> RunAsync(params ToolDefinition[] tools)
        => RunCoreAsync("test-api-key", tools);

    private static async Task<AgentRunResponse> RunCoreAsync(
        string? apiKey,
        IReadOnlyList<ToolDefinition> tools,
        IChatClientFactory? chatClientFactory = null)
    {
        var services = new ServiceCollection();

        if (chatClientFactory is not null)
        {
            services.AddSingleton(chatClientFactory);
        }

        services.AddAgenticAI(options => options.UseOpenAI(apiKey, "test-model"));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = new AgentRunRequest
        {
            Agent = new AgentDefinition("Atlas", "Plan work", "test-model"),
            Input = "Plan a task",
            Tools = tools
        };

        return await runtime.RunAsync(request);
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

        var client = new StubChatClient();
        var factory = new StubChatClientFactory(client);
        var response = await RunCoreAsync(
            null,
            [new FunctionDefinition("get_team", "Read team", handler)],
            factory);

        Assert.Equal("completed", response.Output);
        Assert.Equal(0, calls);
        Assert.Equal(1, factory.CreateCalls);
        Assert.Equal(1, client.ResponseCalls);
    }

    private sealed record UnsupportedTool() : ToolDefinition("unsupported", "Unsupported tool");

    private sealed class StubChatClientFactory(IChatClient client) : IChatClientFactory
    {
        public int CreateCalls { get; private set; }

        public IChatClient Create(string? model = null)
        {
            CreateCalls++;
            return client;
        }
    }

    private sealed class StubChatClient : IChatClient
    {
        public int ResponseCalls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ResponseCalls++;
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "completed")));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
