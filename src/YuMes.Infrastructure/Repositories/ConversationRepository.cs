using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Queries;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ConversationRepository(YuMesDbContext context) : IConversationRepository
{
    private const int MaxPageSize = 100;

    public Task<Conversation?> GetTrackedAsync(Guid ownerUserId, Guid conversationId, CancellationToken token) =>
        WithOrderedMessages(context.Conversations)
            .SingleOrDefaultAsync(c => c.Id == conversationId && c.OwnerUserId == ownerUserId, token);

    public Task<Conversation?> GetAsync(Guid ownerUserId, Guid conversationId, CancellationToken token) =>
        WithOrderedMessages(context.Conversations.AsNoTracking())
            .SingleOrDefaultAsync(c => c.Id == conversationId && c.OwnerUserId == ownerUserId, token);

    public Task<IReadOnlyList<ConversationSummary>> ListByOwnerAsync(
        Guid ownerUserId,
        int skip,
        int take,
        CancellationToken token) =>
        ListSummariesAsync(OwnedBy(ownerUserId), skip, take, token);

    public Task<IReadOnlyList<ConversationSummary>> ListByProjectAgentAsync(
        Guid ownerUserId,
        Guid projectAgentId,
        int skip,
        int take,
        CancellationToken token)
    {
        var conversations = OwnedBy(ownerUserId)
            .Where(c => context.ProjectAgentVersions
                .Any(v => v.Id == c.ProjectAgentVersionId && v.ProjectAgentId == projectAgentId));

        return ListSummariesAsync(conversations, skip, take, token);
    }

    public void Add(Conversation conversation) => context.Conversations.Add(conversation);

    // One round trip loads the whole aggregate; the explicit order makes history deterministic.
    private static IQueryable<Conversation> WithOrderedMessages(IQueryable<Conversation> conversations) =>
        conversations.Include(c => c.Messages.OrderBy(m => m.Sequence));

    private IQueryable<Conversation> OwnedBy(Guid ownerUserId) =>
        context.Conversations.AsNoTracking().Where(c => c.OwnerUserId == ownerUserId);

    private static async Task<IReadOnlyList<ConversationSummary>> ListSummariesAsync(
        IQueryable<Conversation> conversations,
        int skip,
        int take,
        CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(take, MaxPageSize);

        return await conversations
            .OrderByDescending(c => c.CreatedAtUtc)
            .ThenBy(c => c.Id)
            .Skip(skip)
            .Take(take)
            .Select(c => new ConversationSummary(
                c.Id,
                c.ProjectAgentVersionId,
                c.Messages.Count(),
                c.CreatedAtUtc,
                c.UpdatedAtUtc))
            .ToListAsync(token);
    }
}
