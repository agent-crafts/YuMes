using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Context;
using YuMes.Agentic.Core;
using YuMes.Agentic.Middleware;
using YuMes.Agentic.Providers;
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Tests.Runtime;

/// <summary>
/// Pins how typed responses are read and which failures are reported as <see cref="StructuredOutputException"/>.
/// The classification boundary is reading the finished response, so unrelated failures must pass through unchanged.
/// </summary>
public sealed class StructuredOutputFailureTests
{
    private const string Secret = "SECRET-MODEL-TEXT";

    public sealed record Decision(string Recommendation, int Confidence);

    public sealed record Strict
    {
        public required string Recommendation { get; init; }
    }

    [Theory]
    [InlineData("", StructuredOutputFailure.MissingOutput)]
    [InlineData("null", StructuredOutputFailure.MissingOutput)]
    [InlineData("   ", StructuredOutputFailure.InvalidOutput)]
    [InlineData("{\"Recommendation\":\"" + Secret + "\",\"Confidence\":1", StructuredOutputFailure.InvalidOutput)]
    [InlineData("{\"Recommendation\":\"x\",\"Confidence\":\"" + Secret + "\"}", StructuredOutputFailure.InvalidOutput)]
    [InlineData("{\"Recommendation\":5,\"Confidence\":\"" + Secret + "\"}", StructuredOutputFailure.InvalidOutput)]
    [InlineData("[{\"Recommendation\":\"" + Secret + "\",\"Confidence\":1}]", StructuredOutputFailure.InvalidOutput)]
    [InlineData("```json\n{\"Recommendation\":\"" + Secret + "\",\"Confidence\":1}\n```",
        StructuredOutputFailure.InvalidOutput)]
    [InlineData("not JSON " + Secret, StructuredOutputFailure.InvalidOutput)]
    public async Task Unusable_model_responses_raise_structured_output_exception(
        string output,
        StructuredOutputFailure expected)
    {
        var error = await Assert.ThrowsAsync<StructuredOutputException>(() => RunAsync<Decision>(new ScriptedClient(output)));

        Assert.Equal(expected, error.Failure);
        Assert.Equal(typeof(Decision), error.OutputType);
        Assert.Equal("AgentExecution", error.Data["YuMes.ExecutionStage"]);
    }

    [Fact]
    public async Task Missing_required_member_is_a_structured_output_failure()
    {
        var error = await Assert.ThrowsAsync<StructuredOutputException>(
            () => RunAsync<Strict>(new ScriptedClient("{\"Other\":\"" + Secret + "\"}")));

        Assert.Equal(StructuredOutputFailure.InvalidOutput, error.Failure);
    }

    [Theory]
    [InlineData("not JSON " + Secret)]
    [InlineData("{\"Recommendation\":\"x\",\"Confidence\":\"" + Secret + "\"}")]
    [InlineData("")]
    public async Task Failures_never_expose_the_model_output(string output)
    {
        var error = await Assert.ThrowsAsync<StructuredOutputException>(() => RunAsync<Decision>(new ScriptedClient(output)));

        Assert.Null(error.InnerException);
        Assert.DoesNotContain(Secret, error.Message);
        Assert.DoesNotContain(Secret, error.ToString());
        Assert.All(error.Data.Values.Cast<object?>(), value => Assert.DoesNotContain(Secret, value?.ToString() ?? ""));
        Assert.Equal(new[] { "YuMes.ExecutionStage" }, error.Data.Keys.Cast<string>().ToArray());
    }

    [Fact]
    public async Task Validity_is_defined_by_deserialization_not_by_the_generated_schema()
    {
        // These succeed because System.Text.Json accepts them. Only C# `required` members are enforced locally.
        var missingMembers = await RunAsync<Decision>(new ScriptedClient("{}"));
        var explicitNull = await RunAsync<Decision>(new ScriptedClient("{\"Recommendation\":null,\"Confidence\":1}"));
        var unknown = await RunAsync<Decision>(
            new ScriptedClient("{\"Recommendation\":\"x\",\"Confidence\":2,\"Extra\":true}"));
        var requiredNull = await RunAsync<Strict>(new ScriptedClient("{\"Recommendation\":null}"));

        Assert.Equal(new Decision(null!, 0), missingMembers.Output);
        Assert.Null(explicitNull.Output.Recommendation);
        Assert.Equal(new Decision("x", 2), unknown.Output);
        Assert.Null(requiredNull.Output.Recommendation);
    }

    [Fact]
    public async Task Requested_schema_is_an_object_schema_with_the_contract_members()
    {
        var client = new ScriptedClient("{\"Recommendation\":\"x\",\"Confidence\":1}");

        await RunAsync<Decision>(client);

        var format = Assert.IsType<ChatResponseFormatJson>(client.ResponseFormat);
        var schema = format.Schema!.Value;
        Assert.Equal("object", schema.GetProperty("type").GetString());
        Assert.True(schema.GetProperty("properties").TryGetProperty("recommendation", out _));
        Assert.True(schema.GetProperty("properties").TryGetProperty("confidence", out _));
    }

    [Fact]
    public async Task Text_runs_never_raise_structured_output_exceptions()
    {
        using var provider = CreateProvider(new ScriptedClient("not JSON"));
        using var scope = provider.CreateScope();

        var response = await scope.ServiceProvider.GetRequiredService<IAgentRunner>().RunAsync(Request());

        Assert.Equal("not JSON", response.Output);
    }

    // ---- Unrelated failures must keep their original type -------------------------------------------------

    [Fact]
    public async Task Provider_json_exception_is_not_misclassified()
    {
        var thrown = new JsonException("provider payload could not be parsed");

        var error = await Record.ExceptionAsync(() => RunAsync<Decision>(new ScriptedClient(thrown)));

        Assert.Same(thrown, error);
    }

    [Fact]
    public async Task Provider_invalid_operation_is_not_misclassified()
    {
        var thrown = new InvalidOperationException("The deserialized response is null.");

        var error = await Record.ExceptionAsync(() => RunAsync<Decision>(new ScriptedClient(thrown)));

        Assert.Same(thrown, error);
        Assert.Equal("AgentExecution", error!.Data["YuMes.ExecutionStage"]);
    }

    [Theory]
    [InlineData(typeof(JsonException))]
    [InlineData(typeof(InvalidOperationException))]
    public async Task Tool_failures_are_not_misclassified(Type exceptionType)
    {
        var invocations = 0;
        var tool = new FunctionDefinition("lookup", "Looks something up.", () =>
        {
            invocations++;
            throw (Exception)Activator.CreateInstance(exceptionType, "tool failed")!;
        });
        var client = ScriptedClient.CallingTool("lookup", "{\"Recommendation\":\"x\",\"Confidence\":1}");

        // The framework reports a failing tool back to the model instead of failing the run, so the run completes
        // with the model's own answer. Either way the tool's exception must never become a structured-output failure.
        var error = await Record.ExceptionAsync(() => RunAsync<Decision>(client, Request() with { Tools = [tool] }));

        Assert.Equal(1, invocations);
        Assert.IsNotType<StructuredOutputException>(error);
    }

    [Theory]
    [InlineData(typeof(JsonException))]
    [InlineData(typeof(InvalidOperationException))]
    public async Task Middleware_failures_are_not_misclassified(Type exceptionType)
    {
        var tool = new FunctionDefinition("lookup", "Looks something up.", () => "ok");
        var client = ScriptedClient.CallingTool("lookup", "{\"Recommendation\":\"x\",\"Confidence\":1}");
        using var provider = CreateProvider(client, options => options.UseMiddleware<ThrowingMiddleware>());
        ThrowingMiddleware.Exception = (Exception)Activator.CreateInstance(exceptionType, "middleware failed")!;
        ThrowingMiddleware.Invocations = 0;
        using var scope = provider.CreateScope();

        var error = await Record.ExceptionAsync(() => scope.ServiceProvider.GetRequiredService<IAgentRunner>()
            .RunAsync<Decision>(Request() with { Tools = [tool] }));

        Assert.Equal(1, ThrowingMiddleware.Invocations);
        Assert.IsNotType<StructuredOutputException>(error);
    }

    [Fact]
    public async Task A_tool_failure_does_not_hide_a_genuinely_unusable_final_response()
    {
        var tool = new FunctionDefinition("lookup", "Looks something up.", (Func<string>)(() => throw new JsonException("tool failed")));
        var client = ScriptedClient.CallingTool("lookup", "not JSON");

        var error = await Assert.ThrowsAsync<StructuredOutputException>(
            () => RunAsync<Decision>(client, Request() with { Tools = [tool] }));

        Assert.Equal(StructuredOutputFailure.InvalidOutput, error.Failure);
    }

    [Fact]
    public async Task Timeout_is_not_misclassified()
    {
        var client = new ScriptedClient("{\"Recommendation\":\"x\",\"Confidence\":1}") { Delay = TimeSpan.FromSeconds(10) };
        using var provider = CreateProvider(client, options => options.UseRunTimeout(TimeSpan.FromMilliseconds(50)));
        using var scope = provider.CreateScope();

        var error = await Record.ExceptionAsync(
            () => scope.ServiceProvider.GetRequiredService<IAgentRunner>().RunAsync<Decision>(Request()));

        Assert.IsType<TimeoutException>(error);
    }

    [Fact]
    public async Task Cancellation_is_not_misclassified()
    {
        var client = new ScriptedClient("{\"Recommendation\":\"x\",\"Confidence\":1}") { Delay = TimeSpan.FromSeconds(10) };
        using var provider = CreateProvider(client);
        using var scope = provider.CreateScope();
        using var source = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        var error = await Record.ExceptionAsync(() => scope.ServiceProvider.GetRequiredService<IAgentRunner>()
            .RunAsync<Decision>(Request(), source.Token));

        Assert.IsAssignableFrom<OperationCanceledException>(error);
    }

    // ---- Typed runs keep the shared runtime behavior ------------------------------------------------------

    [Fact]
    public async Task Typed_run_combines_tools_history_and_context()
    {
        var invocations = 0;
        var tool = new FunctionDefinition("lookup", "Looks something up.", () =>
        {
            invocations++;
            return "found";
        });
        var client = ScriptedClient.CallingTool("lookup", "{\"Recommendation\":\"Use CQRS\",\"Confidence\":3}");
        var request = Request() with
        {
            Tools = [tool],
            Context = new AgentContext { Items = [new("Project", "YuMes")] }
        };

        var response = await RunAsync<Decision>(client, request);

        Assert.Equal(new Decision("Use CQRS", 3), response.Output);
        Assert.Equal(1, invocations);
        Assert.IsType<ChatResponseFormatJson>(client.ResponseFormat);
        var texts = client.FirstMessages.Select(message => message.Text).ToArray();
        Assert.Contains("Earlier question", texts);
        Assert.Contains(texts, text => text.StartsWith("Host-supplied context"));
    }

    // ---- Helpers ------------------------------------------------------------------------------------------

    private static Task<AgentRunResponse<T>> RunAsync<T>(ScriptedClient client, AgentRunRequest? request = null)
    {
        var provider = CreateProvider(client);
        return Execute();

        async Task<AgentRunResponse<T>> Execute()
        {
            await using var disposable = provider;
            using var scope = provider.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<IAgentRunner>().RunAsync<T>(request ?? Request());
        }
    }

    private static AgentRunRequest Request() => new()
    {
        Agent = new AgentDefinition("Architect", "Recommend an architecture."),
        Input = "Make a decision",
        History = [new AgentConversationTurn("Earlier question", "Earlier answer")]
    };

    private static ServiceProvider CreateProvider(ScriptedClient client, Action<AgentOptions>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new Factory(client));
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null, "test-model");
            configure?.Invoke(options);
        });
        return services.BuildServiceProvider();
    }

    private sealed class Factory(IChatClient client) : IChatClientFactory
    {
        public IChatClient Create(string? model = null) => client;
    }

    public sealed class ThrowingMiddleware : IToolMiddleware
    {
        public static Exception Exception { get; set; } = new InvalidOperationException();
        public static int Invocations { get; set; }

        public ValueTask<object?> InvokeAsync(
            ToolInvocationContext context,
            Func<CancellationToken, ValueTask<object?>> next,
            CancellationToken cancellationToken = default)
        {
            Invocations++;
            throw Exception;
        }
    }

    private sealed class ScriptedClient : IChatClient
    {
        private readonly string? output;
        private readonly Exception? failure;
        private readonly string? toolName;
        private int calls;

        public ScriptedClient(string output) => this.output = output;

        public ScriptedClient(Exception failure) => this.failure = failure;

        private ScriptedClient(string toolName, string output)
        {
            this.toolName = toolName;
            this.output = output;
        }

        public static ScriptedClient CallingTool(string toolName, string output) => new(toolName, output);

        public TimeSpan Delay { get; init; }
        public ChatResponseFormat? ResponseFormat { get; private set; }
        public IReadOnlyList<ChatMessage> FirstMessages { get; private set; } = [];

        public async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            if (Delay > TimeSpan.Zero)
                await Task.Delay(Delay, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();
            ResponseFormat = options?.ResponseFormat;

            if (calls++ == 0)
                FirstMessages = messages.ToList();

            if (failure is not null)
                throw failure;

            if (toolName is not null && calls == 1)
            {
                var call = new FunctionCallContent("call-1", toolName, new Dictionary<string, object?>());
                return new ChatResponse(new ChatMessage(ChatRole.Assistant, [call]));
            }

            return new ChatResponse(new ChatMessage(ChatRole.Assistant, output));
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
