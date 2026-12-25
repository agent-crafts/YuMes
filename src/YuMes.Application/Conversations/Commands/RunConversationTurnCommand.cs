using Mediator;
using YuMes.Agentic.Core;
using YuMes.Application.Agents.Playground;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Application.Tools;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Commands;

// Deliberately has no history member: persistent executions always use the server-stored history.
public sealed record RunConversationTurnCommand(
    Guid AgentId,
    Guid ConversationId,
    string? Prompt,
    Guid? ExpectedProjectId, bool ExplicitScope = false)
    : ICommand<RunConversationTurnResult>;

public sealed record RunConversationTurnResult(
    ConversationStatus Status,
    string? Output = null,
    Guid? ProjectAgentVersionId = null);

public sealed class RunConversationTurnHandler(
    IConversationRepository conversations,
    IProjectAgentRepository projectAgents,
    IAgentRepository agents,
    IUserRepository users,
    IProjectRepository projects,
    AuthorizedToolProvider toolProvider,
    IAgentRunner runtime,
    IUnitOfWork work,
    IApplicationContext context)
    : ICommandHandler<RunConversationTurnCommand, RunConversationTurnResult>
{
    /// <summary>Deadline the web layer enforces on one execution (model and tools).</summary>
    public static readonly TimeSpan ExecutionDeadline = TimeSpan.FromSeconds(90);

    // Longer than the execution deadline, so a live run keeps its claim and a crashed one eventually frees it.
    public static readonly TimeSpan TurnLease = TimeSpan.FromMinutes(3);

    public async ValueTask<RunConversationTurnResult> Handle(
        RunConversationTurnCommand command,
        CancellationToken token)
    {
        if (!await ConversationAccess.ValidateProjectAsync(
                command.ExpectedProjectId, command.ExplicitScope, context, users, projects, token))
        {
            return new RunConversationTurnResult(ConversationStatus.ProjectChanged);
        }

        if (!ConversationMessage.TryNormalizeContent(ConversationMessageRole.User, command.Prompt, out var prompt))
        {
            return new RunConversationTurnResult(ConversationStatus.InvalidInput);
        }

        // Ownership and the project-agent association are proven before the claim, so a conversation that belongs to
        // another user, project or agent is NotFound and can never be reported as Busy (which would leak existence).
        var authorized = await ConversationAccess.GetConversationAsync(
            command.AgentId,
            command.ConversationId,
            context,
            projectAgents,
            conversations,
            token, command.ExpectedProjectId);

        if (authorized is null)
        {
            return new RunConversationTurnResult(ConversationStatus.NotFound);
        }

        var scope = authorized.Scope;

        // Claim before reading history, so every turn that was ever committed is visible and no other request can
        // run the model for this conversation until the claim is released. No transaction is held while it runs.
        var claim = await conversations.TryBeginTurnAsync(scope.UserId, command.ConversationId, TurnLease, token);

        if (claim.Status != ConversationTurnClaimStatus.Claimed)
        {
            var denied = claim.Status == ConversationTurnClaimStatus.Busy
                ? ConversationStatus.Busy
                : ConversationStatus.NotFound;

            return new RunConversationTurnResult(denied);
        }

        try
        {
            return await RunClaimedTurnAsync(command, scope, prompt, claim.TurnId, token);
        }
        finally
        {
            // Release even when the request was cancelled or the runtime failed.
            await conversations.EndTurnAsync(command.ConversationId, claim.TurnId, CancellationToken.None);
        }
    }

    private async Task<RunConversationTurnResult> RunClaimedTurnAsync(
        RunConversationTurnCommand command,
        ConversationScope scope,
        string prompt,
        Guid turnId,
        CancellationToken token)
    {
        // Authorization is rechecked after the claim, from conversation metadata. No message is loaded here.
        var authorized = await ConversationAccess.GetConversationAsync(
            command.AgentId,
            command.ConversationId,
            context,
            projectAgents,
            conversations,
            token, command.ExpectedProjectId);

        // The conversation must belong to this project's assignment of the requested agent, and runs on its pinned
        // version even when a newer one has been published since.
        var conversation = authorized?.Conversation;
        var version = conversation is null
            ? null
            : scope.Assignment.Versions.SingleOrDefault(v => v.Id == conversation.ProjectAgentVersionId);
        var agent = await agents.GetByIdAsync(command.AgentId, token);

        if (authorized?.Scope.UserId != scope.UserId || conversation is null || version is null || agent is null)
        {
            return new RunConversationTurnResult(ConversationStatus.NotFound);
        }

        if (!version.HasConfiguredModel || string.IsNullOrWhiteSpace(version.Instructions))
        {
            return new RunConversationTurnResult(ConversationStatus.Unavailable);
        }

        var executionContext = await PlaygroundContextBuilder.BuildAsync(
            scope.UserId,
            scope.Assignment.ProjectId,
            users,
            projects,
            token);

        if (executionContext is null)
        {
            return new RunConversationTurnResult(ConversationStatus.Unavailable);
        }

        var tools = await toolProvider.ResolveAsync(agent.Id, scope.UserId, token,
            async ct => context.UserId == scope.UserId && await ConversationAccess.AuthorizeAsync(command.AgentId, context, projectAgents, ct, command.ExpectedProjectId) is not null,
            scope.Assignment.ProjectId);

        // Only the newest messages are read, after the claim, so every committed turn is visible.
        var recent = await conversations.GetMessagesAsync(
            scope.UserId,
            conversation.Id,
            beforeSequence: null,
            ConversationHistory.ExecutionWindow,
            token);

        if (context.UserId != scope.UserId ||
            await ConversationAccess.AuthorizeAsync(
                command.AgentId, context, projectAgents, token, command.ExpectedProjectId) is null)
        {
            return new RunConversationTurnResult(ConversationStatus.NotFound);
        }

        // Runtime failures and cancellation propagate: nothing has been stored yet, so history stays consistent.
        var response = await runtime.RunAsync(
            new AgentRunRequest
            {
                Agent = new AgentDefinition(
                    agent.Name,
                    PlaygroundInstructions.Compose(version.Instructions),
                    version.Model,
                    (float)version.Temperature),
                Input = prompt,
                History = ConversationHistory.SelectRecentTurns(recent),
                Context = executionContext,
                Tools = tools
            },
            token);

        var assistant = ConversationMessageRole.Assistant;

        if (!ConversationMessage.TryNormalizeContent(assistant, response.Output, out var answer))
        {
            return new RunConversationTurnResult(ConversationStatus.InvalidResponse);
        }

        return await PersistTurnAsync(
            command,
            scope.UserId,
            conversation.UpdatedAtUtc,
            prompt,
            answer,
            turnId,
            version.Id,
            token);
    }

    // The user message and the assistant response are stored together, or not at all.
    private async Task<RunConversationTurnResult> PersistTurnAsync(
        RunConversationTurnCommand command,
        Guid ownerUserId,
        DateTimeOffset? expectedUpdatedAtUtc,
        string prompt,
        string answer,
        Guid turnId,
        Guid versionId,
        CancellationToken token)
    {
        var status = await work.ExecuteAsync(
            async ct =>
            {
                // Access may have been revoked while the model was running.
                if (context.UserId != ownerUserId ||
                    await ConversationAccess.AuthorizeAsync(
                        command.AgentId, context, projectAgents, ct, command.ExpectedProjectId) is null)
                {
                    return ConversationStatus.NotFound;
                }

                // The append validates the claim in the same transaction, so a lost claim stores nothing.
                var appended = await conversations.AppendTurnAsync(
                    ownerUserId,
                    command.ConversationId,
                    turnId,
                    expectedUpdatedAtUtc,
                    prompt,
                    answer,
                    ct);

                return appended switch
                {
                    ConversationAppendStatus.Appended => ConversationStatus.Succeeded,
                    ConversationAppendStatus.NotFound => ConversationStatus.NotFound,
                    _ => ConversationStatus.Conflict,
                };
            },
            ConversationStatus.Succeeded,
            _ => ConversationStatus.Conflict,
            token);

        return status == ConversationStatus.Succeeded
            ? new RunConversationTurnResult(status, answer, versionId)
            : new RunConversationTurnResult(status);
    }
}
