using System.Diagnostics;
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using YuMes.Agentic.Context;
using YuMes.Agentic.Middleware;
using YuMes.Agentic.Providers;
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Core;

/// <summary>Executes agent requests through Microsoft Agent Framework.</summary>
internal sealed class AgentRunner(
    IChatClientFactory chatClientFactory,
    IServiceScopeFactory scopeFactory,
    AgentOptions options,
    ILogger<AgentRunner>? logger = null) : IAgentRunner
{
    private const string ExecutionStageMetadataKey = "YuMes.ExecutionStage";
    private const string ModelSetupStage = "ModelSetup";
    private const string ToolResolutionStage = "ToolResolution";
    private const string AgentSetupStage = "AgentSetup";
    private const string AgentExecutionStage = "AgentExecution";
    private const string ResourceCleanupStage = "ResourceCleanup";

    private readonly IChatClientFactory _chatClientFactory =
        chatClientFactory ?? throw new ArgumentNullException(nameof(chatClientFactory));

    private readonly ILogger<AgentRunner> _logger = options.EnableLogging
        ? logger ?? NullLogger<AgentRunner>.Instance
        : NullLogger<AgentRunner>.Instance;

    public Task<AgentRunResponse> RunAsync(
        AgentRunRequest request,
        CancellationToken cancellationToken = default)
        => ExecuteAsync(request, async (agent, messages, token) =>
        {
            var response = await agent.RunAsync(messages, cancellationToken: token);
            return new AgentRunResponse(response.Text);
        }, cancellationToken);

    public Task<AgentRunResponse<T>> RunAsync<T>(
        AgentRunRequest request,
        CancellationToken cancellationToken = default)
        => ExecuteAsync(request, async (agent, messages, token) =>
        {
            // The model call, tools and middleware run inside RunAsync<T>, so their failures propagate unchanged.
            // Only reading Result converts the finished response, which makes that the structured-output boundary.
            var response = await agent.RunAsync<T>(messages, cancellationToken: token);
            return new AgentRunResponse<T>(ReadStructuredResult(response));
        }, cancellationToken);

    private static T ReadStructuredResult<T>(AgentResponse<T> response)
    {
        try
        {
            return response.Result;
        }
        catch (JsonException)
        {
            // Malformed, truncated, wrongly typed or missing-required-member JSON. The parser exception is dropped
            // because its message can quote part of the model output.
            throw new StructuredOutputException(typeof(T), StructuredOutputFailure.InvalidOutput);
        }
        catch (InvalidOperationException)
        {
            // MAF reports an empty response or a null JSON value this way when Result is read.
            throw new StructuredOutputException(typeof(T), StructuredOutputFailure.MissingOutput);
        }
    }

    private async Task<TResponse> ExecuteAsync<TResponse>(
        AgentRunRequest request,
        Func<AIAgent, IReadOnlyList<ChatMessage>, CancellationToken, Task<TResponse>> execute,
        CancellationToken cancellationToken)
    {
        ValidateRequest(request, cancellationToken);
        var context = ContextComposer.Compose(request.Context, options.Context);

        // Share a cooperative deadline across tool resolution and agent execution.
        using var deadline = CreateDeadline(cancellationToken);
        string? abortReason = null;

        // Preserve the first middleware abort reason if multiple calls race.
        void AbortRun(string reason)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);
            Interlocked.CompareExchange(ref abortReason, reason, null);
            deadline.Cancel();
        }

        var executionStage = ModelSetupStage;
        var startedTimestamp = Stopwatch.GetTimestamp();
        var runId = Guid.NewGuid();
        _logger.LogInformation("Agent {AgentName} run {RunId} started", request.Agent.Name, runId);

        try
        {
            TResponse response;
            Exception? primaryFailure = null;
            IChatClient? chatClient = null;
            AsyncServiceScope? runScope = null;

            try
            {
                deadline.Token.ThrowIfCancellationRequested();
                chatClient = _chatClientFactory.Create(request.Agent.Model);

                executionStage = ToolResolutionStage;
                deadline.Token.ThrowIfCancellationRequested();
                runScope = scopeFactory.CreateAsyncScope();
                var services = runScope.Value.ServiceProvider;
                var toolFactory = services.GetRequiredService<ToolFactory>();
                var tools = await toolFactory.CreateAsync(request.Tools, deadline.Token);
                _logger.LogDebug("Agent run {RunId} resolved {ToolCount} tools", runId, tools.Count);

                executionStage = AgentSetupStage;
                deadline.Token.ThrowIfCancellationRequested();
                var agent = BuildAgent(chatClient, request, context, tools, services, AbortRun, deadline.Token);
                var messages = BuildMessages(request, context);
                _logger.LogDebug("Agent run {RunId} configured agent and middleware", runId);

                executionStage = AgentExecutionStage;
                deadline.Token.ThrowIfCancellationRequested();
                response = await execute(agent, messages, deadline.Token);
                deadline.Token.ThrowIfCancellationRequested();
                executionStage = ResourceCleanupStage;
            }
            catch (Exception exception)
            {
                primaryFailure = exception;
                throw;
            }
            finally
            {
                await DisposeResourcesAsync(runScope, chatClient, primaryFailure, runId);
            }

            deadline.Token.ThrowIfCancellationRequested();

            _logger.LogInformation(
                "Agent run {RunId} completed in {ElapsedMilliseconds} ms",
                runId,
                Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds);
            return response;
        }
        // Distinguish an internal deadline or middleware abort from caller cancellation.
        catch (Exception exception) when (
            deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested &&
            (exception is OperationCanceledException || Volatile.Read(ref abortReason) is not null))
        {
            var reason = Volatile.Read(ref abortReason);
            _logger.LogWarning(
                "Agent run {RunId} {Outcome} at {ExecutionStage} after {ElapsedMilliseconds} ms",
                runId,
                reason is null ? "timed out" : "aborted",
                executionStage,
                Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds);
            if (reason is not null)
            {
                var failure = new AgentExecutionAbortedException(exception);
                failure.Data[ExecutionStageMetadataKey] = executionStage;
                throw failure;
            }

            throw CreateTimeoutException(exception, executionStage);
        }
        catch (OperationCanceledException exception)
        {
            exception.Data[ExecutionStageMetadataKey] = executionStage;
            _logger.LogDebug(
                "Agent run {RunId} cancelled at {ExecutionStage} after {ElapsedMilliseconds} ms",
                runId,
                executionStage,
                Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds);
            throw;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(
                "Agent run {RunId} failed at {ExecutionStage} with {ExceptionType} after {ElapsedMilliseconds} ms",
                runId,
                executionStage,
                exception.GetType().Name,
                Stopwatch.GetElapsedTime(startedTimestamp).TotalMilliseconds);
            exception.Data[ExecutionStageMetadataKey] = executionStage;
            throw;
        }
    }

    private async ValueTask DisposeResourcesAsync(
        AsyncServiceScope? runScope,
        IChatClient? chatClient,
        Exception? primaryFailure,
        Guid runId)
    {
        Exception? cleanupFailure = null;

        try
        {
            if (runScope is { } scope)
            {
                await scope.DisposeAsync();
            }
        }
        catch (Exception exception)
        {
            cleanupFailure = exception;
        }

        try
        {
            chatClient?.Dispose();
        }
        catch (Exception exception)
        {
            if (cleanupFailure is null)
            {
                cleanupFailure = exception;
            }
            else
            {
                _logger.LogWarning(
                    "Agent run {RunId} client cleanup also failed with {ExceptionType}",
                    runId,
                    exception.GetType().Name);
            }
        }

        if (cleanupFailure is null)
        {
            return;
        }

        if (primaryFailure is not null)
        {
            _logger.LogWarning(
                "Agent run {RunId} cleanup also failed with {ExceptionType}",
                runId,
                cleanupFailure.GetType().Name);
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(cleanupFailure).Throw();
    }

    private static void ValidateRequest(AgentRunRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Agent);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Agent.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Agent.Instructions);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Input);
        if (request.MaxToolInvocations is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.MaxToolInvocations));
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private CancellationTokenSource CreateDeadline(CancellationToken cancellationToken)
    {
        var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(options.RunTimeout);
        return deadline;
    }

    private AIAgent BuildAgent(
        IChatClient chatClient,
        AgentRunRequest request,
        string context,
        IReadOnlyList<AITool> tools,
        IServiceProvider services,
        Action<string> abortRun,
        CancellationToken cancellationToken)
    {
        var builder = CreateAgent(chatClient, request, context, tools).AsBuilder();

        // Adapt framework-independent middleware to the MAF function invocation pipeline.
        foreach (var middleware in services.GetServices<IToolMiddleware>())
        {
            var adapter = new ToolMiddlewareAdapter(middleware, request, abortRun, cancellationToken);
            builder.Use(adapter.InvokeAsync);
        }

        return builder.Build();
    }

    private static AIAgent CreateAgent(
        IChatClient chatClient,
        AgentRunRequest request,
        string context,
        IReadOnlyList<AITool> tools)
    {
        var instructions = string.IsNullOrEmpty(context)
            ? request.Agent.Instructions
            : request.Agent.Instructions + "\n\n" + ContextPromptConstants.ContextDataHandlingInstruction;

        return chatClient.AsAIAgent(new ChatClientAgentOptions
        {
            Name = request.Agent.Name,
            ChatOptions = new ChatOptions
            {
                Instructions = instructions,
                Temperature = request.Agent.Temperature,
                Tools = tools.Count == 0 ? null : tools.ToList()
            }
        });
    }

    private static List<ChatMessage> BuildMessages(AgentRunRequest request, string context)
    {
        var messages = new List<ChatMessage>();

        if (!string.IsNullOrEmpty(context))
        {
            messages.Add(new ChatMessage(
                ChatRole.User,
                ContextPromptConstants.HostSuppliedContextMessagePrefix + context));
        }

        // Preserve chronological user/assistant turns before appending the current input.
        foreach (var turn in request.History ?? [])
        {
            messages.Add(new ChatMessage(ChatRole.User, turn.User));
            messages.Add(new ChatMessage(ChatRole.Assistant, turn.Assistant));
        }

        messages.Add(new ChatMessage(ChatRole.User, request.Input));
        return messages;
    }

    private static TimeoutException CreateTimeoutException(
        Exception exception,
        string executionStage)
    {
        var failure = new TimeoutException(
            "Agent execution exceeded the configured deadline.",
            exception);

        failure.Data[ExecutionStageMetadataKey] = executionStage;
        failure.Data["YuMes.ExecutionDeadlineExceeded"] = true;
        return failure;
    }
}
