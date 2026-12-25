using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using YuMes.Agentic;
using YuMes.Agentic.Context;
using YuMes.Agentic.Core;
using YuMes.Agentic.Providers;
using YuMes.Agentic.Tools;
using YuMes.Application.Tools;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tests.Agents;

/// <summary>
/// Runs a typed request through the same <c>AddAgenticAI</c> registration the web application uses, with the
/// application's authorized tool resolution, so the product seam is exercised without adding a product feature.
/// </summary>
public sealed class StructuredOutputCompositionTests
{
    public sealed record Decision(string Recommendation, int Confidence);

    [Fact]
    public async Task Typed_run_uses_authorized_tools_history_and_context_through_the_product_registration()
    {
        var invocations = 0;
        var authorizationChecks = 0;
        var catalog = Catalog(() => authorizationChecks++);
        var provider = new AuthorizedToolProvider(
            catalog,
            [new NativeTool(() => invocations++)],
            NullLogger<AuthorizedToolProvider>.Instance);
        var tools = await provider.ResolveAsync(Guid.NewGuid(), Guid.NewGuid(), default);
        var client = new Client("{\"Recommendation\":\"Use CQRS\",\"Confidence\":4}", callTool: "lookup");

        var response = await RunAsync(client, Request(tools));

        Assert.Equal(new Decision("Use CQRS", 4), response.Output);
        Assert.Equal(1, invocations);
        Assert.True(authorizationChecks >= 1, "The application authorization callback was not consulted.");
        Assert.IsType<ChatResponseFormatJson>(client.ResponseFormat);
        var texts = client.FirstMessages.Select(message => message.Text).ToArray();
        Assert.Contains("Earlier question", texts);
        Assert.Contains(texts, text => text.StartsWith("Host-supplied context"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not JSON")]
    [InlineData("{\"Recommendation\":5,\"Confidence\":\"high\"}")]
    public async Task Unusable_model_output_surfaces_as_a_classified_failure_with_the_execution_stage(string output)
    {
        var error = await Assert.ThrowsAsync<StructuredOutputException>(
            () => RunAsync(new Client(output), Request([])));

        Assert.Equal(typeof(Decision), error.OutputType);
        Assert.Equal("AgentExecution", error.Data["YuMes.ExecutionStage"]);
        Assert.Null(error.InnerException);
    }

    private static async Task<AgentRunResponse<Decision>> RunAsync(Client client, AgentRunRequest request)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new Factory(client));

        // Mirrors the registration in the web application's composition root.
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null, "test-model");
            options.UseRunTimeout(TimeSpan.FromMinutes(2));
            options.UseExecutionBudget(budget => budget.MaxToolInvocations = 10);
        });

        await using var root = services.BuildServiceProvider();
        await using var scope = root.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAgentRunner>().RunAsync<Decision>(request);
    }

    private static AgentRunRequest Request(IReadOnlyList<ToolDefinition> tools) => new()
    {
        Agent = new AgentDefinition("Architect", "Recommend an architecture."),
        Input = "Make a decision",
        History = [new AgentConversationTurn("Earlier question", "Earlier answer")],
        Context = new AgentContext { Items = [new("project.name", "YuMes")] },
        Tools = tools
    };

    private static IToolRepository Catalog(Action onAuthorize) =>
        TestProxy<IToolRepository>.Create((method, args) => method.Name switch
        {
            "ListAuthorizedAsync" => Task.FromResult<IReadOnlyList<AuthorizedTool>>(
                [new AuthorizedTool(Guid.NewGuid(), "lookup", "Looks something up.", ToolType.Native)]),
            "IsAuthorizedAsync" => AuthorizeAsync(onAuthorize),
            _ => throw new NotSupportedException(method.Name)
        });

    private static Task<bool> AuthorizeAsync(Action onAuthorize)
    {
        onAuthorize();
        return Task.FromResult(true);
    }

    private sealed class NativeTool(Action onInvoke) : IFunctionProvider
    {
        public FunctionDefinition GetDefinition() => new("lookup", "Looks something up.", () =>
        {
            onInvoke();
            return "found";
        });
    }

    private sealed class Factory(IChatClient client) : IChatClientFactory
    {
        public IChatClient Create(string? model = null) => client;
    }

    private sealed class Client(string output, string? callTool = null) : IChatClient
    {
        private int calls;

        public ChatResponseFormat? ResponseFormat { get; private set; }
        public IReadOnlyList<ChatMessage> FirstMessages { get; private set; } = [];

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ResponseFormat = options?.ResponseFormat;

            if (calls++ == 0)
            {
                FirstMessages = messages.ToList();

                if (callTool is not null)
                {
                    var call = new FunctionCallContent("call-1", callTool, new Dictionary<string, object?>());
                    return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [call])));
                }
            }

            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, output)));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose()
        {
        }
    }
}
