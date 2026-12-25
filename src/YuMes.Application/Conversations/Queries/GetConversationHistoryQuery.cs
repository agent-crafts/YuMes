using Mediator;
using YuMes.Agentic.Core;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Queries;

// Deliberately accepts identifiers only: history always comes from the persisted conversation, never from the caller.
public sealed record GetConversationHistoryQuery(Guid AgentId, Guid ConversationId, Guid? ProjectId = null)
    : IQuery<GetConversationHistoryResult>;

public sealed record GetConversationHistoryResult(
    ConversationStatus Status,
    Guid? ProjectAgentVersionId,
    IReadOnlyList<AgentConversationTurn> History);

public sealed class GetConversationHistoryHandler(
    IConversationRepository conversations,
    IProjectAgentRepository projectAgents,
    IApplicationContext context)
    : IQueryHandler<GetConversationHistoryQuery, GetConversationHistoryResult>
{
    public async ValueTask<GetConversationHistoryResult> Handle(
        GetConversationHistoryQuery query,
        CancellationToken token)
    {
        var authorized = await ConversationAccess.GetConversationAsync(
            query.AgentId,
            query.ConversationId,
            context,
            projectAgents,
            conversations,
            token, query.ProjectId);

        if (authorized is null)
        {
            return new GetConversationHistoryResult(ConversationStatus.NotFound, null, []);
        }

        var conversation = authorized.Conversation;
        var recent = await conversations.GetMessagesAsync(
            authorized.Scope.UserId,
            conversation.Id,
            beforeSequence: null,
            ConversationHistory.ExecutionWindow,
            token);
        var history = ConversationHistory.SelectRecentTurns(recent);

        return new GetConversationHistoryResult(
            ConversationStatus.Succeeded,
            conversation.ProjectAgentVersionId,
            history);
    }
}
