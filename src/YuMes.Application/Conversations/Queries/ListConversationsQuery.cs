using Mediator;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Application.Conversations.Models;
using YuMes.Domain.Queries;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Queries;

public sealed record ListConversationsQuery(
    Guid AgentId,
    int Skip = 0,
    int Take = ListConversationsQuery.DefaultPageSize) : IQuery<ListConversationsResult>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed record ListConversationsResult(
    ConversationStatus Status,
    IReadOnlyList<ConversationSummary> Items,
    IReadOnlyDictionary<Guid, ConversationVersionInfo>? Versions = null);

public sealed class ListConversationsHandler(
    IConversationRepository conversations,
    IProjectAgentRepository projectAgents,
    IApplicationContext context)
    : IQueryHandler<ListConversationsQuery, ListConversationsResult>
{
    public async ValueTask<ListConversationsResult> Handle(ListConversationsQuery query, CancellationToken token)
    {
        var scope = await ConversationAccess.AuthorizeAsync(query.AgentId, context, projectAgents, token);

        if (scope is null)
        {
            return new ListConversationsResult(ConversationStatus.NotFound, []);
        }

        if (query.Skip < 0 || query.Take < 1 || query.Take > ListConversationsQuery.MaxPageSize)
        {
            return new ListConversationsResult(ConversationStatus.InvalidInput, []);
        }

        // Scoped to the authenticated owner and this project's assignment of the requested agent.
        var items = await conversations.ListByProjectAgentAsync(
            scope.UserId,
            scope.Assignment.Id,
            query.Skip,
            query.Take,
            token);

        // Pinned version numbers come from the same authorized assignment, so they never reveal other agents.
        var versions = scope.Assignment.Versions.ToDictionary(
            v => v.Id,
            v => new ConversationVersionInfo(v.VersionNumber, v.HasConfiguredModel ? v.Model : string.Empty));

        return new ListConversationsResult(ConversationStatus.Succeeded, items, versions);
    }
}
