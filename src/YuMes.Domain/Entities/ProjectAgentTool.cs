using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

/// <summary>A project-local tool assignment independent of catalog defaults and agent versions.</summary>
public sealed class ProjectAgentTool : Base
{
    private ProjectAgentTool(Guid projectAgentId, Guid toolId)
    {
        ProjectAgentId = projectAgentId != Guid.Empty
            ? projectAgentId
            : throw new ArgumentException("Project agent is required.", nameof(projectAgentId));

        ToolId = toolId != Guid.Empty
            ? toolId
            : throw new ArgumentException("Tool is required.", nameof(toolId));
    }

    public Guid ProjectAgentId { get; private set; }
    public Guid ToolId { get; private set; }
    public ToolStatus Status { get; private set; } = ToolStatus.Disabled;

    internal static ProjectAgentTool Create(Guid projectAgentId, Guid toolId) => new(projectAgentId, toolId);

    internal void Enable() => SetStatus(ToolStatus.Active);

    internal void Disable() => SetStatus(ToolStatus.Disabled);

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
