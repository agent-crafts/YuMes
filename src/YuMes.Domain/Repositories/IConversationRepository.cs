using YuMes.Domain.Entities;

namespace YuMes.Domain.Repositories;

/// <summary>
/// Every read is scoped to the owning user. Writes are staged until SaveChangesAsync commits the current scope.
/// </summary>
public interface IConversationRepository
{
    /// <summary>
    /// Returns the owner's conversation metadata without any messages, for authorization and reading.
    /// Returns null when the conversation does not exist or belongs to another user.
    /// </summary>
    Task<Conversation?> GetByIdAsync(Guid ownerUserId, Guid conversationId, CancellationToken token);

    /// <summary>
    /// Returns at most <paramref name="take"/> of the newest messages of the owner's conversation, oldest first,
    /// for reading only. The limit is applied by the database. Returns an empty list when the conversation does
    /// not exist or belongs to another user.
    /// </summary>
    Task<IReadOnlyList<ConversationMessage>> GetRecentMessagesAsync(
        Guid ownerUserId,
        Guid conversationId,
        int take,
        CancellationToken token);

    /// <summary>Lists the owner's conversations, newest first.</summary>
    Task<IReadOnlyList<ConversationSummary>> ListByOwnerAsync(
        Guid ownerUserId,
        int skip,
        int take,
        CancellationToken token);

    /// <summary>Lists the owner's conversations with any version of one project agent, newest first.</summary>
    Task<IReadOnlyList<ConversationSummary>> ListByProjectAgentAsync(
        Guid ownerUserId,
        Guid projectAgentId,
        int skip,
        int take,
        CancellationToken token);

    void Add(Conversation conversation);

    /// <summary>
    /// Claims the exclusive right to run one turn of the owner's conversation, without holding a transaction.
    /// The claim expires after the lease so a crashed request cannot block the conversation forever.
    /// </summary>
    Task<ConversationTurnClaim> TryBeginTurnAsync(
        Guid ownerUserId,
        Guid conversationId,
        TimeSpan lease,
        CancellationToken token);

    /// <summary>
    /// Stores the user message and the assistant reply as one append, in the caller's unit of work. One statement
    /// validates ownership, the unexpired turn claim and <paramref name="expectedUpdatedAtUtc"/> (the conversation's
    /// UpdatedAtUtc when the turn read it), then allocates the next sequences. A stale execution, or a history change
    /// made since the turn read the conversation, stores nothing. Existing messages are not loaded.
    /// </summary>
    Task<ConversationAppendStatus> AppendTurnAsync(
        Guid ownerUserId,
        Guid conversationId,
        Guid turnId,
        DateTimeOffset? expectedUpdatedAtUtc,
        string userContent,
        string assistantContent,
        CancellationToken token);

    /// <summary>Releases the claim if it is still the one identified by the turn id.</summary>
    Task EndTurnAsync(Guid conversationId, Guid turnId, CancellationToken token);
}

public enum ConversationTurnClaimStatus { Claimed, Busy, NotFound }

public enum ConversationAppendStatus { Appended, Conflict, NotFound }

public readonly record struct ConversationTurnClaim(ConversationTurnClaimStatus Status, Guid TurnId = default);

/// <summary>Conversation header for listings, without the message history.</summary>
public sealed record ConversationSummary(
    Guid Id,
    Guid ProjectAgentVersionId,
    int MessageCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
