using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Queries;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;
using YuMes.Infrastructure.Persistence.Configurations;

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

    public async Task<ConversationTurnClaim> TryBeginTurnAsync(
        Guid ownerUserId,
        Guid conversationId,
        TimeSpan lease,
        CancellationToken token)
    {
        var now = DateTimeOffset.UtcNow;
        var turnId = Guid.NewGuid();
        Guid? claimedBy = turnId;
        DateTimeOffset? expiresAt = now + lease;

        // One conditional UPDATE is the atomic compare-and-set. It deliberately leaves updated_at_utc untouched
        // so the optimistic concurrency token on the conversation is only advanced by real history changes.
        var claimed = await context.Conversations
            .Where(c => c.Id == conversationId && c.OwnerUserId == ownerUserId)
            .Where(c => EF.Property<Guid?>(c, ConversationRepositoryColumns.ActiveTurnId) == null
                || EF.Property<DateTimeOffset?>(c, ConversationRepositoryColumns.ActiveTurnExpiresAtUtc) <= now)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(c => EF.Property<Guid?>(c, ConversationRepositoryColumns.ActiveTurnId), claimedBy)
                    .SetProperty(
                        c => EF.Property<DateTimeOffset?>(c, ConversationRepositoryColumns.ActiveTurnExpiresAtUtc),
                        expiresAt),
                token);

        if (claimed == 1)
        {
            return new ConversationTurnClaim(ConversationTurnClaimStatus.Claimed, turnId);
        }

        var exists = await context.Conversations
            .AnyAsync(c => c.Id == conversationId && c.OwnerUserId == ownerUserId, token);

        var status = exists ? ConversationTurnClaimStatus.Busy : ConversationTurnClaimStatus.NotFound;

        return new ConversationTurnClaim(status);
    }

    public Task<bool> IsTurnHeldAsync(Guid conversationId, Guid turnId, CancellationToken token)
    {
        var now = DateTimeOffset.UtcNow;

        return context.Conversations.AnyAsync(
            c => c.Id == conversationId
                && EF.Property<Guid?>(c, ConversationRepositoryColumns.ActiveTurnId) == turnId
                && EF.Property<DateTimeOffset?>(c, ConversationRepositoryColumns.ActiveTurnExpiresAtUtc) > now,
            token);
    }

    public async Task EndTurnAsync(Guid conversationId, Guid turnId, CancellationToken token)
    {
        Guid? none = null;
        DateTimeOffset? noExpiry = null;

        await context.Conversations
            .Where(c => c.Id == conversationId
                && EF.Property<Guid?>(c, ConversationRepositoryColumns.ActiveTurnId) == turnId)
            .ExecuteUpdateAsync(
                set => set
                    .SetProperty(c => EF.Property<Guid?>(c, ConversationRepositoryColumns.ActiveTurnId), none)
                    .SetProperty(
                        c => EF.Property<DateTimeOffset?>(c, ConversationRepositoryColumns.ActiveTurnExpiresAtUtc),
                        noExpiry),
                token);
    }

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
            .OrderByDescending(c => c.UpdatedAtUtc ?? c.CreatedAtUtc)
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
