using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>Availability of a catalog tool for one project agent assignment.</summary>
public sealed class ProjectAgentTool : Base
{
    private ProjectAgentTool(Guid projectAgentId, Guid toolId)
    {
        ProjectAgentId = projectAgentId != Guid.Empty
            ? projectAgentId : throw new ArgumentException("Project agent is required.", nameof(projectAgentId));
        ToolId = toolId != Guid.Empty
            ? toolId : throw new ArgumentException("Tool is required.", nameof(toolId));
    }

    public Guid ProjectAgentId { get; private set; }
    public Guid ToolId { get; private set; }
    public ToolStatus Status { get; private set; } = ToolStatus.Disabled;

    public static ProjectAgentTool Create(Guid projectAgentId, Guid toolId) => new(projectAgentId, toolId);

    public void Enable() => SetStatus(ToolStatus.Active);

    public void Disable() => SetStatus(ToolStatus.Disabled);

    private void SetStatus(ToolStatus status)
    {
        if (Status == status)
        {
            return;
        }

        Status = status;
        MarkUpdated();
    }
}
