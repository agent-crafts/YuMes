using YuMes.Domain.Enums;

namespace YuMes.Application.Conversations.Models;

public sealed record ConversationDetail(
    Guid Id,
    Guid AgentId,
    Guid ProjectAgentVersionId,
    int VersionNumber,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    IReadOnlyList<ConversationMessageDetail> Messages);

public sealed record ConversationMessageDetail(
    int Sequence,
    ConversationMessageRole Role,
    string Content,
    DateTimeOffset CreatedAtUtc);
