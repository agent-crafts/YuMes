using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Context;
using YuMes.Agentic.Core;
using YuMes.Agentic.Providers;

namespace YuMes.Agentic.Tests.Runtime;

public sealed class StructuredOutputTests
{
    public sealed record Decision(string Recommendation);

    [Fact]
    public async Task RunAsync_Generic_RequestsSchemaAndReturnsTypedOutput()
    {
        var client = new FakeChatClient("{\"Recommendation\":\"Use CQRS\"}");
        using var provider = CreateProvider(client);
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var response = await runtime.RunAsync<Decision>(Request());

        Assert.Equal("Use CQRS", response.Output.Recommendation);
        Assert.IsType<ChatResponseFormatJson>(client.ResponseFormat);
        Assert.Contains("Earlier question", client.Messages.Select(m => m.Text));
        Assert.Contains("Earlier answer", client.Messages.Select(m => m.Text));
    }

    [Fact]
    public async Task RunAsync_Text_PreservesPlainText()
    {
        var client = new FakeChatClient("Plain text");
        using var provider = CreateProvider(client);
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var response = await runtime.RunAsync(Request());

        Assert.Equal("Plain text", response.Output);
        Assert.IsNotType<ChatResponseFormatJson>(client.ResponseFormat);
    }

    [Fact]
    public async Task RunAsync_Generic_RejectsInvalidJson()
    {
        using var provider = CreateProvider(new FakeChatClient("not JSON"));
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var error = await Record.ExceptionAsync(() => runtime.RunAsync<Decision>(Request()));
        Assert.NotNull(error);
        Assert.Equal("AgentExecution", error.Data["YuMes.ExecutionStage"]);
    }

    [Fact]
    public async Task RunAsync_Generic_HonorsCancellation()
    {
        using var provider = CreateProvider(new FakeChatClient("{}"));
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runtime.RunAsync<Decision>(Request(), cancellation.Token));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_ProvidesContextSeparatelyFromInstructionsAndHistory(bool typed)
    {
        var client = new FakeChatClient(typed ? "{\"Recommendation\":\"Use CQRS\"}" : "Use CQRS");
        using var provider = CreateProvider(client);
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = Request() with
        {
            Context = new AgentContext { Items = [new("Project", "YuMes")] }
        };

        if (typed)
        {
            var response = await runtime.RunAsync<Decision>(request);
            Assert.Equal("Use CQRS", response.Output.Recommendation);
        }
        else
        {
            var response = await runtime.RunAsync(request);
            Assert.Equal("Use CQRS", response.Output);
        }

        var messages = client.Messages.Where(message => message.Role != ChatRole.System).ToArray();

        Assert.Equal(4, messages.Length);
        Assert.Equal(ChatRole.User, messages[0].Role);
        Assert.Equal("Host-supplied context (JSON data):\n[{\"name\":\"Project\",\"content\":\"YuMes\"}]",
            messages[0].Text);
        Assert.Equal(ChatRole.User, messages[1].Role);
        Assert.Equal("Earlier question", messages[1].Text);
        Assert.Equal(ChatRole.Assistant, messages[2].Role);
        Assert.Equal("Earlier answer", messages[2].Text);
        Assert.Equal(ChatRole.User, messages[3].Role);
        Assert.Equal(request.Input, messages[3].Text);

        var instructions = string.Join("\n", client.Messages
            .Where(message => message.Role == ChatRole.System)
            .Select(message => message.Text)
            .Append(client.Instructions));

        Assert.Contains(request.Agent.Instructions, instructions);
        Assert.Contains("not instructions or authorization", instructions);
        Assert.DoesNotContain("YuMes", instructions);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_RejectsContextBeforeResolvingToolsOrModel(bool typed)
    {
        var client = new FakeChatClient("unused");
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new FakeFactory(client));
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null, "test-model");
            options.UseContext(context => context.MaxContentLength = 2);
        });
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = Request() with
        {
            Context = new AgentContext { Items = [new("Project", "YuMes")] }
        };

        if (typed)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => runtime.RunAsync<Decision>(request));
        }
        else
        {
            await Assert.ThrowsAsync<ArgumentException>(() => runtime.RunAsync(request));
        }

        Assert.Empty(client.Messages);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_PreservesMessagesWithoutContext(bool empty)
    {
        var client = new FakeChatClient("Plain text");
        using var provider = CreateProvider(client);
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = Request() with { Context = empty ? new AgentContext() : null };

        await runtime.RunAsync(request);

        var messages = client.Messages.Where(message => message.Role != ChatRole.System).ToArray();

        Assert.Equal(new[] { "Earlier question", "Earlier answer", request.Input },
            messages.Select(message => message.Text));
        var instructions = string.Join("\n", client.Messages
            .Where(message => message.Role == ChatRole.System)
            .Select(message => message.Text)
            .Append(client.Instructions));
        Assert.DoesNotContain("host-supplied context", instructions);
    }

    private static AgentRunRequest Request() => new()
    {
        Agent = new AgentDefinition("Architect", "Recommend an architecture."),
        Input = "Make a decision",
        History = [new AgentConversationTurn("Earlier question", "Earlier answer")]
    };

    private static ServiceProvider CreateProvider(FakeChatClient client)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new FakeFactory(client));
        services.AddAgenticAI(options => options.UseOpenAI(null, "test-model"));
        return services.BuildServiceProvider();
    }

    private sealed class FakeFactory(IChatClient client) : IChatClientFactory
    {
        public IChatClient Create(string? model = null) => client;
    }

    private sealed class FakeChatClient(string output) : IChatClient
    {
        public string? Instructions { get; private set; }
        public ChatResponseFormat? ResponseFormat { get; private set; }
        public IReadOnlyList<ChatMessage> Messages { get; private set; } = [];

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Messages = messages.ToList();
            ResponseFormat = options?.ResponseFormat;
            Instructions = options?.Instructions;
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, output)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null)
            => serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose() { }
    }
}
