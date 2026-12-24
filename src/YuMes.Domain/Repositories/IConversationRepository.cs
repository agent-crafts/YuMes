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
    /// Reads one page of the owner's conversation messages, for reading only. Executes immediately against the
    /// database; it never stages changes. With <paramref name="beforeSequence"/> null the page holds the newest
    /// messages. Otherwise it holds only messages whose sequence is strictly lower than the cursor, so the caller
    /// can page backwards with the lowest sequence it already has. Filtering, descending order and the limit are
    /// applied by the database, and the page is returned in chronological order. <paramref name="take"/> must be
    /// between 1 and 500. Returns an empty list when the conversation does not exist or belongs to another user.
    /// </summary>
    Task<IReadOnlyList<ConversationMessage>> GetMessagesAsync(
        Guid ownerUserId,
        Guid conversationId,
        int? beforeSequence,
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
    /// Stages the user message and the assistant reply, to be stored by the caller's unit of work. The statements
    /// that check and mutate the database run immediately, so the call requires an active database transaction and
    /// throws InvalidOperationException otherwise, before anything is changed. Inside that transaction one statement
    /// validates ownership, the unexpired turn claim and <paramref name="expectedUpdatedAtUtc"/> (the conversation's
    /// UpdatedAtUtc when the turn read it), locks the conversation row, and updates UpdatedAtUtc. Next sequences are
    /// then read from the newest stored message. A stale execution, or a history change made since the turn read the
    /// conversation, returns Conflict and stages nothing. Existing messages are never loaded or tracked.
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

/// <summary>
/// Conversation header for listings. FirstMessagePreview is the first 80 characters of the first user message,
/// or null when the conversation has no user message yet. It is projected by the listing query, not loaded.
/// </summary>
public sealed record ConversationSummary(
    Guid Id,
    Guid ProjectAgentVersionId,
    int MessageCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    string? FirstMessagePreview = null);
