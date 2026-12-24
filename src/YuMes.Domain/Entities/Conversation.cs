using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>
/// A user's persistent interaction history with one configured project agent version.
/// Ownership and version association are fixed at creation; later agent publications do not change them.
/// The aggregate holds conversation metadata only. Messages are stored separately and appended per turn.
/// </summary>
public sealed class Conversation : Base
{
    // EF binds this constructor when materializing stored conversations.
    private Conversation(Guid ownerUserId, Guid projectAgentVersionId)
    {
        OwnerUserId = ownerUserId;
        ProjectAgentVersionId = projectAgentVersionId;
    }

    public Guid OwnerUserId { get; }
    public Guid ProjectAgentVersionId { get; }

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
}
