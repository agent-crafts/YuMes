using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;
using YuMes.Domain.Enums;
using YuMes.Infrastructure.Persistence.Configurations;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ConversationRepository(YuMesDbContext context) : IConversationRepository
{
    private const int MaxPageSize = 100;
    private const int MaxMessagePageSize = 500;
    private const int PreviewLength = 80;

    public Task<Conversation?> GetByIdAsync(Guid ownerUserId, Guid conversationId, CancellationToken token) =>
        context.Conversations
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == conversationId && c.OwnerUserId == ownerUserId, token);

    public async Task<IReadOnlyList<ConversationMessage>> GetMessagesAsync(
        Guid ownerUserId,
        Guid conversationId,
        int? beforeSequence,
        int take,
        CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(take, MaxMessagePageSize);
        if (beforeSequence is < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(beforeSequence), "A cursor must be a positive sequence.");
        }

        // The owner check is part of the same query, so another user's messages are never returned.
        var messages = context.ConversationMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId
                && context.Conversations.Any(c => c.Id == conversationId && c.OwnerUserId == ownerUserId));

        if (beforeSequence is { } cursor)
        {
            messages = messages.Where(m => m.Sequence < cursor);
        }

        var page = await messages
            .OrderByDescending(m => m.Sequence)
            .Take(take)
            .ToListAsync(token);

        page.Reverse();

        return page;
    }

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

    public async Task<ConversationAppendStatus> AppendTurnAsync(
        Guid ownerUserId,
        Guid conversationId,
        Guid turnId,
        DateTimeOffset? expectedUpdatedAtUtc,
        string userContent,
        string assistantContent,
        CancellationToken token)
    {
        // Fails before any mutation: the row lock and sequence allocation are only safe inside the unit of work.
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Appending a turn requires an active database transaction.");
        }

        var now = DateTimeOffset.UtcNow;
        DateTimeOffset? updatedAt = now;

        // The conditional UPDATE validates ownership, the unexpired claim and the history token, and takes the
        // conversation row lock for the rest of the transaction. Concurrent appends to this conversation wait here, so
        // the sequence read below cannot interleave with another append. It touches no message rows.
        var appended = await context.Conversations
            .Where(c => c.Id == conversationId && c.OwnerUserId == ownerUserId)
            .Where(c => EF.Property<Guid?>(c, ConversationRepositoryColumns.ActiveTurnId) == turnId
                && EF.Property<DateTimeOffset?>(c, ConversationRepositoryColumns.ActiveTurnExpiresAtUtc) > now
                && c.UpdatedAtUtc == expectedUpdatedAtUtc)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.UpdatedAtUtc, updatedAt), token);

        if (appended == 0)
        {
            var exists = await context.Conversations
                .AnyAsync(c => c.Id == conversationId && c.OwnerUserId == ownerUserId, token);

            return exists ? ConversationAppendStatus.Conflict : ConversationAppendStatus.NotFound;
        }

        // Only the newest sequence is read, through the unique (conversation_id, sequence) index.
        var lastSequence = await context.ConversationMessages
            .Where(m => m.ConversationId == conversationId)
            .Select(m => (int?)m.Sequence)
            .MaxAsync(token) ?? 0;

        context.ConversationMessages.Add(
            ConversationMessage.Create(conversationId, lastSequence + 1, ConversationMessageRole.User, userContent));
        context.ConversationMessages.Add(
            ConversationMessage.Create(
                conversationId,
                lastSequence + 2,
                ConversationMessageRole.Assistant,
                assistantContent));

        return ConversationAppendStatus.Appended;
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

    private IQueryable<Conversation> OwnedBy(Guid ownerUserId) =>
        context.Conversations.AsNoTracking().Where(c => c.OwnerUserId == ownerUserId);

    private async Task<IReadOnlyList<ConversationSummary>> ListSummariesAsync(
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
                context.ConversationMessages
                    .Where(m => m.ConversationId == c.Id)
                    .Select(m => (int?)m.Sequence)
                    .Max() ?? 0,
                c.CreatedAtUtc,
                c.UpdatedAtUtc,

                // Correlated subquery in the same statement: no message collection is loaded, and the
                // (conversation_id, sequence) index serves the ordering.
                context.ConversationMessages
                    .Where(m => m.ConversationId == c.Id && m.Role == ConversationMessageRole.User)
                    .OrderBy(m => m.Sequence)
                    .Select(m => m.Content.Substring(0, PreviewLength))
                    .FirstOrDefault()))
            .ToListAsync(token);
    }
}
