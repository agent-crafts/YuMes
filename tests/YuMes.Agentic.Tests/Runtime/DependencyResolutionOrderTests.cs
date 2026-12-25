using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using YuMes.Agentic.Core;
using YuMes.Agentic.Middleware;
using YuMes.Agentic.Mcp;
using YuMes.Agentic.Providers;
using YuMes.Agentic.Providers.OpenAI;
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Tests.Runtime;

public sealed class DependencyResolutionOrderTests
{
    public sealed record Decision(string Recommendation);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Invalid_local_model_configuration_fails_before_mcp_initialization(bool structured)
    {
        var authorizationCalls = 0;
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new OpenAIChatClientFactory(null, null));
        services.AddAgenticAI(options => options.UseOpenAI(null));

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = Request(
            model: null,
            tools:
            [
                new McpToolDefinition(
                    "remote_tool",
                    "remote_tool",
                    "A remote tool.",
                    new McpConnectionOptions(new Uri("https://example.invalid/mcp")))
                {
                    Authorize = _ =>
                    {
                        authorizationCalls++;
                        return Task.FromResult(true);
                    }
                }
            ]);

        InvalidOperationException error;
        if (structured)
        {
            error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => runtime.RunAsync<Decision>(request));
        }
        else
        {
            error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => runtime.RunAsync(request));
        }

        Assert.Equal("OpenAI model is not configured.", error.Message);
        Assert.Equal("ModelSetup", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(0, authorizationCalls);
    }

    [Fact]
    public async Task Valid_model_resolves_and_executes_tools_before_disposing_the_client()
    {
        var toolInvocations = 0;
        var client = new TrackingChatClient((call, _) => Task.FromResult(
            call == 0
                ? new ChatResponse(new ChatMessage(
                    ChatRole.Assistant,
                    [new FunctionCallContent("call-1", "lookup", new Dictionary<string, object?>())]))
                : new ChatResponse(new ChatMessage(ChatRole.Assistant, "completed"))));
        var factory = new TrackingChatClientFactory(client);

        using var root = CreateProvider(factory);
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = Request(
            "test-model",
            [
                new FunctionDefinition(
                    "lookup",
                    "Looks up a value.",
                    (Func<string>)(() =>
                    {
                        toolInvocations++;
                        return "found";
                    }))
            ]);

        var response = await runtime.RunAsync(request);

        Assert.Equal("completed", response.Output);
        Assert.Equal(1, toolInvocations);
        Assert.Equal("test-model", factory.LastRequestedModel);
        Assert.Equal(2, client.Calls);
        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Tool_resolution_failures_keep_their_stage_and_dispose_the_model_client()
    {
        var authorizationCalls = 0;
        var client = new TrackingChatClient((_, _) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "unused"))));
        var factory = new TrackingChatClientFactory(client);

        using var root = CreateProvider(factory);
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var tool = new McpToolDefinition(
            "remote_tool",
            "remote_tool",
            "A remote tool.",
            new McpConnectionOptions(new Uri("https://10.0.0.1/mcp")))
        {
            Authorize = _ =>
            {
                authorizationCalls++;
                return Task.FromResult(true);
            }
        };

        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => runtime.RunAsync(Request("test-model", [tool])));

        Assert.Equal("ToolResolution", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(1, authorizationCalls);
        Assert.Equal(1, factory.CreateCalls);
        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Agent_setup_failures_keep_their_stage_and_dispose_the_model_client()
    {
        var client = new TrackingChatClient((_, _) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "unused"))));
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TrackingChatClientFactory(client));
        services.AddScoped<IToolMiddleware>(
            _ => throw new InvalidOperationException("Middleware setup failed."));
        services.AddAgenticAI(options => options.UseOpenAI(null, "default-model"));

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => runtime.RunAsync(Request("test-model")));

        Assert.Equal("Middleware setup failed.", error.Message);
        Assert.Equal("AgentSetup", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(0, client.Calls);
        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Caller_cancellation_is_preserved_and_disposes_the_model_client()
    {
        using var cancellation = new CancellationTokenSource();
        var client = new TrackingChatClient((_, token) =>
        {
            cancellation.Cancel();
            return Task.FromCanceled<ChatResponse>(token);
        });
        var factory = new TrackingChatClientFactory(client);

        using var root = CreateProvider(factory);
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runtime.RunAsync(Request("test-model"), cancellation.Token));

        Assert.Equal(1, factory.CreateCalls);
        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Precancelled_request_does_not_create_model_client()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var client = new TrackingChatClient((_, _) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "unused"))));
        var factory = new TrackingChatClientFactory(client);

        using var root = CreateProvider(factory);
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runtime.RunAsync(Request("test-model"), cancellation.Token));

        Assert.Equal(0, factory.CreateCalls);
        Assert.Equal(0, client.Calls);
    }

    [Fact]
    public async Task Cancellation_during_model_setup_stops_before_tool_resolution()
    {
        using var cancellation = new CancellationTokenSource();
        var client = new TrackingChatClient((_, _) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "unused"))));
        var factory = new CancellingChatClientFactory(client, cancellation);
        using var root = CreateProvider(factory);
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runtime.RunAsync(Request("test-model"), cancellation.Token));

        Assert.Equal("ToolResolution", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(0, client.Calls);
        Assert.Equal(1, client.DisposeCount);
    }

    private sealed class CancellingChatClientFactory(
        TrackingChatClient client,
        CancellationTokenSource cancellation) : IChatClientFactory
    {
        public IChatClient Create(string? model = null)
        {
            cancellation.Cancel();
            return client;
        }
    }

    [Fact]
    public async Task Cleanup_failure_disposes_scope_before_client_and_does_not_log_success()
    {
        var disposalOrder = new List<string>();
        var client = new TrackingChatClient((_, _) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "completed"))),
            () => disposalOrder.Add("chat client"));
        var logger = new RecordingLogger();
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TrackingChatClientFactory(client));
        services.AddSingleton<ILogger<AgentRunner>>(logger);
        services.AddScoped<IToolMiddleware>(
            _ => new ThrowingDisposeMiddleware(() => disposalOrder.Add("run scope")));
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null, "default-model");
            options.UseLogging();
        });

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => runtime.RunAsync(Request("test-model")));

        Assert.Equal("ResourceCleanup", error.Data["YuMes.ExecutionStage"]);
        Assert.DoesNotContain(
            logger.Messages,
            message => message.Contains("completed in", StringComparison.Ordinal));
        Assert.Equal(1, client.DisposeCount);
        Assert.Equal(new[] { "run scope", "chat client" }, disposalOrder);
    }

    [Fact]
    public async Task Ordinary_failure_after_deadline_preserves_original_exception()
    {
        var failure = new InvalidOperationException("Model failed.");
        var client = new TrackingChatClient(async (_, token) =>
        {
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw failure;
            }

            throw new InvalidOperationException("Expected deadline cancellation.");
        });

        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TrackingChatClientFactory(client));
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null, "default-model");
            options.UseRunTimeout(TimeSpan.FromSeconds(2));
        });

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => runtime.RunAsync(Request("test-model")));

        Assert.Same(failure, error);
        Assert.Equal("AgentExecution", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Middleware_abort_is_not_reported_as_timeout()
    {
        var client = new TrackingChatClient((_, _) => Task.FromResult(
            new ChatResponse(new ChatMessage(
                ChatRole.Assistant,
                [new FunctionCallContent("call-1", "lookup", new Dictionary<string, object?>())]))));

        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TrackingChatClientFactory(client));
        services.AddScoped<IToolMiddleware, AbortingMiddleware>();
        services.AddAgenticAI(options => options.UseOpenAI(null, "default-model"));

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = Request("test-model",
            [new FunctionDefinition("lookup", "Looks up a value.", (Func<string>)(() => "found"))]);

        var error = await Assert.ThrowsAsync<AgentExecutionAbortedException>(
            () => runtime.RunAsync(request));

        Assert.Equal("AgentExecution", error.Data["YuMes.ExecutionStage"]);
        Assert.NotNull(error.InnerException);
        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Tool_budget_exhaustion_aborts_runtime_without_executing_excess_tool()
    {
        var toolInvocations = 0;
        var client = new TrackingChatClient((call, _) => Task.FromResult(
            new ChatResponse(new ChatMessage(
                ChatRole.Assistant,
                [new FunctionCallContent($"call-{call}", "lookup", new Dictionary<string, object?>())]))));

        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TrackingChatClientFactory(client));
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null, "default-model");
            options.UseExecutionBudget(budget => budget.MaxToolInvocations = 1);
        });

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var request = Request("test-model",
            [
                new FunctionDefinition("lookup", "Looks up a value.", (Func<string>)(() =>
                {
                    toolInvocations++;
                    return "found";
                }))
            ]);

        var error = await Assert.ThrowsAsync<AgentExecutionAbortedException>(
            () => runtime.RunAsync(request));

        Assert.Equal("AgentExecution", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(1, toolInvocations);
        Assert.Equal(2, client.Calls);
        Assert.Equal(1, client.DisposeCount);
    }

    private sealed class AbortingMiddleware : IToolMiddleware
    {
        public ValueTask<object?> InvokeAsync(
            ToolInvocationContext context,
            Func<CancellationToken, ValueTask<object?>> next,
            CancellationToken cancellationToken)
        {
            context.AbortRun("Test policy stopped execution.");
            throw new InvalidOperationException("Test policy stopped execution.");
        }
    }

    [Fact]
    public async Task Caller_cancellation_during_cleanup_does_not_return_success()
    {
        using var cancellation = new CancellationTokenSource();
        var client = new TrackingChatClient(
            (_, _) => Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "completed"))),
            () => cancellation.Cancel());

        using var root = CreateProvider(new TrackingChatClientFactory(client));
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => runtime.RunAsync(Request("test-model"), cancellation.Token));

        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Deadline_during_cleanup_does_not_return_success()
    {
        CancellationToken executionToken = default;
        var client = new TrackingChatClient(
            (_, token) =>
            {
                executionToken = token;
                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "completed")));
            },
            () =>
            {
                Assert.True(executionToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(10)));
            });

        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TrackingChatClientFactory(client));
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null, "default-model");
            options.UseRunTimeout(TimeSpan.FromSeconds(2));
        });

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var error = await Assert.ThrowsAsync<TimeoutException>(
            () => runtime.RunAsync(Request("test-model")));

        Assert.Equal("ResourceCleanup", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(true, error.Data["YuMes.ExecutionDeadlineExceeded"]);
        Assert.Equal(1, client.DisposeCount);
    }

    [Fact]
    public async Task Execution_failure_is_preserved_when_both_resources_fail_cleanup()
    {
        var failure = new InvalidOperationException("Model failed.");
        var disposalOrder = new List<string>();
        var client = new TrackingChatClient(
            (_, _) => Task.FromException<ChatResponse>(failure),
            () =>
            {
                disposalOrder.Add("chat client");
                throw new InvalidOperationException("Client cleanup failed.");
            });

        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TrackingChatClientFactory(client));
        services.AddScoped<IToolMiddleware>(
            _ => new ThrowingDisposeMiddleware(() => disposalOrder.Add("run scope")));
        services.AddAgenticAI(options => options.UseOpenAI(null, "default-model"));

        using var root = services.BuildServiceProvider();
        using var scope = root.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => runtime.RunAsync(Request("test-model")));

        Assert.Same(failure, error);
        Assert.Equal("AgentExecution", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(new[] { "run scope", "chat client" }, disposalOrder);
    }

    private static ServiceProvider CreateProvider(IChatClientFactory factory)
    {
        var services = new ServiceCollection();
        services.AddSingleton(factory);
        services.AddAgenticAI(options => options.UseOpenAI(null, "default-model"));
        return services.BuildServiceProvider();
    }

    private static AgentRunRequest Request(
        string? model,
        IReadOnlyList<ToolDefinition>? tools = null) =>
        new()
        {
            Agent = new AgentDefinition("Atlas", "Plan engineering work.", model),
            Input = "Plan a task.",
            Tools = tools
        };

    private sealed class TrackingChatClientFactory(TrackingChatClient client) : IChatClientFactory
    {
        public int CreateCalls { get; private set; }
        public string? LastRequestedModel { get; private set; }

        public IChatClient Create(string? model = null)
        {
            CreateCalls++;
            LastRequestedModel = model;
            return client;
        }
    }

    private sealed class TrackingChatClient(
        Func<int, CancellationToken, Task<ChatResponse>> getResponse,
        Action? onDispose = null) : IChatClient
    {
        public int Calls { get; private set; }
        public int DisposeCount { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return getResponse(Calls++, cancellationToken);
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose()
        {
            DisposeCount++;
            onDispose?.Invoke();
        }
    }

    private sealed class ThrowingDisposeMiddleware(Action onDispose) : IToolMiddleware, IDisposable
    {
        public ValueTask<object?> InvokeAsync(
            ToolInvocationContext context,
            Func<CancellationToken, ValueTask<object?>> next,
            CancellationToken cancellationToken) =>
            next(cancellationToken);

        public void Dispose()
        {
            onDispose();
            throw new InvalidOperationException("Scoped cleanup failed.");
        }
    }

    private sealed class RecordingLogger : ILogger<AgentRunner>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
