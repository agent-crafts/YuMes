using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>Availability of a catalog agent within one project.</summary>
public sealed class ProjectAgent : Base
{
    private ProjectAgent(Guid projectId, Guid agentId)
    {
        ProjectId = projectId != Guid.Empty ? projectId : throw new ArgumentException("Project is required.");
        AgentId = agentId != Guid.Empty ? agentId : throw new ArgumentException("Agent is required.");
    }

    public Guid ProjectId { get; private set; }
    public Guid AgentId { get; private set; }
    public AgentStatus Status { get; private set; } = AgentStatus.Disabled;

    public static ProjectAgent Create(Guid projectId, Guid agentId) => new(projectId, agentId);

    public void Enable() => SetStatus(AgentStatus.Active);
    public void Disable() => SetStatus(AgentStatus.Disabled);

    private void SetStatus(AgentStatus status)
    {
        if (Status == status) return;
        Status = status;
        MarkUpdated();
    }
}
