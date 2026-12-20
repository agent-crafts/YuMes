using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>Availability of a catalog tool within one project.</summary>
public sealed class ProjectTool : Base
{
    private ProjectTool(Guid projectId, Guid toolId)
    {
        ProjectId = projectId != Guid.Empty ? projectId : throw new ArgumentException("Project is required.");
        ToolId = toolId != Guid.Empty ? toolId : throw new ArgumentException("Tool is required.");
    }

    public Guid ProjectId { get; private set; }
    public Guid ToolId { get; private set; }
    public ToolStatus Status { get; private set; } = ToolStatus.Disabled;

    public static ProjectTool Create(Guid projectId, Guid toolId) => new(projectId, toolId);

    public void Enable() => SetStatus(ToolStatus.Active);
    public void Disable() => SetStatus(ToolStatus.Disabled);

    private void SetStatus(ToolStatus status)
    {
        if (Status == status) return;
        Status = status;
        MarkUpdated();
    }
}
