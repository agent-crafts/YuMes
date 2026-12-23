using YuMes.Domain.Entities;
using YuMes.Domain.Queries;

namespace YuMes.Domain.Repositories;

/// <summary>
/// Every read is scoped to the owning user. Writes are staged until SaveChangesAsync commits the current scope.
/// </summary>
public interface IConversationRepository
{
    /// <summary>
    /// Returns the owner's conversation with its complete history in sequence order, tracked for appending messages.
    /// Returns null when the conversation does not exist or belongs to another user.
    /// </summary>
    Task<Conversation?> GetTrackedAsync(Guid ownerUserId, Guid conversationId, CancellationToken token);

    /// <summary>
    /// Returns the owner's conversation with its complete history in sequence order, for reading only.
    /// Returns null when the conversation does not exist or belongs to another user.
    /// </summary>
    Task<Conversation?> GetAsync(Guid ownerUserId, Guid conversationId, CancellationToken token);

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
}
