using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>
/// A user's persistent interaction history with one configured project agent version.
/// Ownership and version association are fixed at creation; later agent publications do not change them.
/// </summary>
public sealed class Conversation : Base
{
    private readonly List<ConversationMessage> messages = [];

    // EF binds this constructor when materializing stored conversations.
    private Conversation(Guid ownerUserId, Guid projectAgentVersionId)
    {
        OwnerUserId = ownerUserId;
        ProjectAgentVersionId = projectAgentVersionId;
    }

    public Guid OwnerUserId { get; }
    public Guid ProjectAgentVersionId { get; }

    /// <summary>
    /// Sequence of the newest stored message, or 0 for an empty conversation. It is persisted with the conversation,
    /// so the next sequence never depends on which messages happen to be loaded.
    /// </summary>
    public int LastMessageSequence { get; private set; }

    /// <summary>
    /// Only the messages present in this instance: those appended in the current scope, never the stored history.
    /// Read stored history with <c>IConversationRepository.ListRecentMessagesAsync</c>.
    /// </summary>
    public IReadOnlyList<ConversationMessage> LoadedMessages => messages.AsReadOnly();

    public static Conversation Create(Guid ownerUserId, ProjectAgentVersion version)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new ArgumentException("Owner is required.", nameof(ownerUserId));
        }

        ArgumentNullException.ThrowIfNull(version);
        if (version.Status != AgentVersionStatus.Active || !version.HasConfiguredModel)
        {
            throw new ArgumentException("A new conversation requires an active, configured agent version.", nameof(version));
        }

        return new(ownerUserId, version.Id);
    }

    public ConversationMessage AddMessage(ConversationMessageRole role, string content)
    {
        // Sequence is contiguous from 1. The message is created first, so invalid content never advances it.
        var sequence = LastMessageSequence + 1;
        var message = ConversationMessage.Create(Id, sequence, role, content);
        messages.Add(message);
        LastMessageSequence = sequence;
        MarkUpdated();
        return message;
    }
}
