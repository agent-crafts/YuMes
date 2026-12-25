using Mediator;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Application.Conversations.Models;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Queries;

// BeforeSequence null returns the newest page; otherwise the page holds messages older than that sequence.
public sealed record GetConversationQuery(Guid AgentId, Guid ConversationId, int? BeforeSequence = null, Guid? ProjectId = null)
    : IQuery<GetConversationResult>;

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
            token, query.ProjectId);

        if (authorized is null)
        {
            return new GetConversationResult(ConversationStatus.NotFound);
        }

        var (scope, conversation) = authorized;
        // One extra message tells whether older messages exist without a separate count query.
        var page = await conversations.GetMessagesAsync(
            scope.UserId,
            conversation.Id,
            query.BeforeSequence,
            ConversationHistory.DisplayWindow + 1,
            token);
        var hasOlder = page.Count > ConversationHistory.DisplayWindow;
        var messages = page
            .Skip(hasOlder ? 1 : 0)
            .Select(m => new ConversationMessageDetail(m.Sequence, m.Role, m.Content, m.CreatedAtUtc))
            .ToList();
        var pinned = scope.Assignment.Versions.Single(v => v.Id == conversation.ProjectAgentVersionId);
        var newer = scope.Assignment.Versions.SingleOrDefault(v => v.CanUpgradeFrom(pinned));
        var detail = new ConversationDetail(
            conversation.Id,
            scope.Assignment.AgentId,
            conversation.ProjectAgentVersionId,
            ToInfo(pinned),
            newer is null ? null : ToInfo(newer),
            conversation.CreatedAtUtc,
            conversation.UpdatedAtUtc,
            messages,
            hasOlder,
            hasOlder ? messages[0].Sequence : null);

        return new GetConversationResult(ConversationStatus.Succeeded, detail);
    }

    private static ConversationVersionInfo ToInfo(Domain.Entities.ProjectAgentVersion version) =>
        new(version.VersionNumber, version.HasConfiguredModel ? version.Model : string.Empty);
}
