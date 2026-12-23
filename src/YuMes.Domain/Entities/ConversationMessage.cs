using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>An immutable entry in a conversation's ordered history.</summary>
public sealed class ConversationMessage : Base
{
    public const int ContentLimit = 12000;

    // EF binds this constructor when materializing stored messages.
    private ConversationMessage(Guid conversationId, int sequence, ConversationMessageRole role, string content)
    {
        ConversationId = conversationId;
        Sequence = sequence;
        Role = role;
        Content = content;
    }

    internal static ConversationMessage Create(Guid conversationId, int sequence, ConversationMessageRole role, string content)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sequence, 1);
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Use a defined message role.");
        }

        return new(
            conversationId,
            sequence,
            role,
            Agent.ValidateText(content, ContentLimit, nameof(content)));
    }

    public Guid ConversationId { get; }
    public int Sequence { get; }
    public ConversationMessageRole Role { get; }
    public string Content { get; }
}
