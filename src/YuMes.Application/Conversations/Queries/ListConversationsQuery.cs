using Mediator;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Application.Conversations.Models;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Queries;

public sealed record ListConversationsQuery(
    Guid AgentId,
    int Skip = 0,
    int Take = ListConversationsQuery.DefaultPageSize, Guid? ProjectId = null) : IQuery<ListConversationsResult>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed record ListConversationsResult(
    ConversationStatus Status,
    IReadOnlyList<PlaygroundConversationSummary> Items);

public sealed class ListConversationsHandler(
    IConversationRepository conversations,
    IProjectAgentRepository projectAgents,
    IApplicationContext context)
    : IQueryHandler<ListConversationsQuery, ListConversationsResult>
{
    public async ValueTask<ListConversationsResult> Handle(ListConversationsQuery query, CancellationToken token)
    {
        var scope = await ConversationAccess.AuthorizeAsync(query.AgentId, context, projectAgents, token, query.ProjectId);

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

        var versions = scope.Assignment.Versions.ToDictionary(version => version.Id);
        var itemsWithVersions = items.Select(item =>
        {
            var version = versions.GetValueOrDefault(item.ProjectAgentVersionId);
            return new PlaygroundConversationSummary(
                item.Id,
                item.ProjectAgentVersionId,
                item.MessageCount,
                item.CreatedAtUtc,
                item.FirstMessagePreview,
                version is null
                    ? null
                    : new ConversationVersionInfo(version.VersionNumber,
                        version.HasConfiguredModel ? version.Model : string.Empty));
        }).ToArray();

        return new ListConversationsResult(ConversationStatus.Succeeded, itemsWithVersions);
    }
}

public sealed record PlaygroundConversationSummary(
    Guid Id,
    Guid ProjectAgentVersionId,
    int MessageCount,
    DateTimeOffset CreatedAtUtc,
    string? FirstMessagePreview,
    ConversationVersionInfo? Version);
