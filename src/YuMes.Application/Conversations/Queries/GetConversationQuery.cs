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
        var authorized = await ConversationAccess.GetConversationAsync(
            query.AgentId,
            query.ConversationId,
            context,
            projectAgents,
            conversations,
            token);

        if (authorized is null)
        {
            return new GetConversationResult(ConversationStatus.NotFound);
        }

        var (scope, conversation) = authorized;
        var messages = conversation.Messages
            .Select(m => new ConversationMessageDetail(m.Sequence, m.Role, m.Content, m.CreatedAtUtc))
            .ToList();
        var detail = new ConversationDetail(
            conversation.Id,
            scope.Assignment.AgentId,
            conversation.ProjectAgentVersionId,
            ToInfo(scope.Assignment.Versions.Single(v => v.Id == conversation.ProjectAgentVersionId)),
            conversation.CreatedAtUtc,
            conversation.UpdatedAtUtc,
            messages);

        return new GetConversationResult(ConversationStatus.Succeeded, detail);
    }

    private static ConversationVersionInfo ToInfo(Domain.Entities.ProjectAgentVersion version) =>
        new(version.VersionNumber, version.HasConfiguredModel ? version.Model : string.Empty);
}
