using System.Diagnostics.CodeAnalysis;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>An immutable entry in a conversation's ordered history.</summary>
public sealed class ConversationMessage : Base
{
    // Match the Playground history limits so stored turns can be replayed without truncation.
    public const int UserContentLimit = 12000;
    public const int AssistantContentLimit = 64000;

    // EF binds this constructor when materializing stored messages.
    private ConversationMessage(Guid conversationId, int sequence, ConversationMessageRole role, string content)
    {
        ConversationId = conversationId;
        Sequence = sequence;
        Role = role;
        Content = content;
    }

    /// <summary>
    /// Creates a validated message. Callers number messages per conversation, contiguously from 1; the persistence
    /// layer enforces uniqueness of (conversation, sequence).
    /// </summary>
    public static ConversationMessage Create(
        Guid conversationId,
        int sequence,
        ConversationMessageRole role,
        string content)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sequence, 1);
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Use a defined message role.");
        }

        var limit = ContentLimitFor(role);
        return new(
            conversationId,
            sequence,
            role,
            Agent.ValidateText(content, limit, nameof(content)));
    }

    /// <summary>Applies the stored-message content rules without throwing, so callers can validate before acting.</summary>
    public static bool TryNormalizeContent(
        ConversationMessageRole role,
        string? content,
        [NotNullWhen(true)] out string? normalized)
    {
        normalized = null;

        if (!Enum.IsDefined(role) || content is null)
        {
            return false;
        }

        try
        {
            normalized = Agent.ValidateText(content, ContentLimitFor(role), nameof(content));
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static int ContentLimitFor(ConversationMessageRole role) => role switch
    {
        ConversationMessageRole.User => UserContentLimit,
        ConversationMessageRole.Assistant => AssistantContentLimit,
        _ => throw new ArgumentOutOfRangeException(nameof(role), "Use a defined message role."),
    };

    public Guid ConversationId { get; }
    public int Sequence { get; }
    public ConversationMessageRole Role { get; }
    public string Content { get; }
}
