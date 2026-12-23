using Mediator;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Application.Conversations.Models;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Queries;

public sealed record GetConversationQuery(Guid AgentId, Guid ConversationId) : IQuery<GetConversationResult>;

public sealed record GetConversationResult(ConversationStatus Status, ConversationDetail? Conversation = null);

public sealed class GetConversationHandler(
    IConversationRepository conversations,
    IProjectAgentRepository projectAgents,
    IApplicationContext context)
    : IQueryHandler<GetConversationQuery, GetConversationResult>
{
    public async ValueTask<GetConversationResult> Handle(GetConversationQuery query, CancellationToken token)
    {
        var scope = await ConversationAccess.AuthorizeAsync(query.AgentId, context, projectAgents, token);

        if (scope is null)
        {
            return new GetConversationResult(ConversationStatus.NotFound);
        }

        // The repository only returns conversations owned by the authenticated user.
        var conversation = await conversations.GetAsync(scope.UserId, query.ConversationId, token);

        // The stored version must belong to this project's assignment of the requested agent.
        if (conversation is null
            || !scope.Assignment.Versions.Any(v => v.Id == conversation.ProjectAgentVersionId))
        {
            return new GetConversationResult(ConversationStatus.NotFound);
        }

        var messages = conversation.Messages
            .Select(m => new ConversationMessageDetail(m.Sequence, m.Role, m.Content, m.CreatedAtUtc))
            .ToList();
        var detail = new ConversationDetail(
            conversation.Id,
            scope.Assignment.AgentId,
            conversation.ProjectAgentVersionId,
            conversation.CreatedAtUtc,
            conversation.UpdatedAtUtc,
            messages);

        return new GetConversationResult(ConversationStatus.Succeeded, detail);
    }
}
