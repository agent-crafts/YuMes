namespace YuMes.Domain.Queries;

/// <summary>Conversation header for listings, without the message history.</summary>
public sealed record ConversationSummary(
    Guid Id,
    Guid ProjectAgentVersionId,
    int MessageCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
