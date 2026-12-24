using YuMes.Domain.Enums;

namespace YuMes.Application.Conversations.Models;

public sealed record ConversationDetail(
    Guid Id,
    Guid AgentId,
    Guid ProjectAgentVersionId,
    ConversationVersionInfo Version,
    ConversationVersionInfo? NewerVersion,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    IReadOnlyList<ConversationMessageDetail> Messages,
    bool HasOlderMessages = false,
    int? OlderMessagesBeforeSequence = null);

public sealed record ConversationMessageDetail(
    int Sequence,
    ConversationMessageRole Role,
    string Content,
    DateTimeOffset CreatedAtUtc);

/// <summary>The version a conversation is pinned to, for display only.</summary>
public sealed record ConversationVersionInfo(int Number, string Model);
