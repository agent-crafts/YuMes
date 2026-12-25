using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Tests.Entities;

public class ProjectAgentToolTests
{
    [Fact]
    public void Tool_activation_is_independent_across_agents_and_projects()
    {
        var projectId = Guid.NewGuid();
        var agentId = Guid.NewGuid();
        var toolId = Guid.NewGuid();

        var first = ProjectAgent.Create(projectId, agentId);
        var second = ProjectAgent.Create(projectId, Guid.NewGuid());
        var third = ProjectAgent.Create(Guid.NewGuid(), agentId);

        var firstTool = ProjectAgentTool.Create(first.Id, toolId);
        var secondTool = ProjectAgentTool.Create(second.Id, toolId);
        var thirdTool = ProjectAgentTool.Create(third.Id, toolId);

        Assert.Equal(ToolStatus.Disabled, firstTool.Status);
        Assert.Equal(first.Id, firstTool.ProjectAgentId);
        Assert.Equal(toolId, firstTool.ToolId);

        firstTool.Enable();
        secondTool.Enable();
        thirdTool.Enable();
        firstTool.Disable();

        Assert.Equal(ToolStatus.Disabled, firstTool.Status);
        Assert.Equal(ToolStatus.Active, secondTool.Status);
        Assert.Equal(ToolStatus.Active, thirdTool.Status);
    }

    [Fact]
    public void Empty_assignment_or_tool_identifier_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => ProjectAgentTool.Create(Guid.Empty, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => ProjectAgentTool.Create(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void Repeated_status_changes_do_not_update_the_entity()
    {
        var tool = ProjectAgentTool.Create(Guid.NewGuid(), Guid.NewGuid());

        tool.Disable();
        Assert.Null(tool.UpdatedAtUtc);

        tool.Enable();
        var updatedAt = tool.UpdatedAtUtc;
        Assert.NotNull(updatedAt);

        tool.Enable();
        Assert.Equal(updatedAt, tool.UpdatedAtUtc);
    }
}
