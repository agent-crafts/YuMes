using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Tests.Entities;

public class ProjectAgentToolTests
{
    [Fact]
    public void Tool_assignments_are_disabled_by_default_and_isolated_between_projects()
    {
        var agentId = Guid.NewGuid();
        var toolId = Guid.NewGuid();
        var first = ProjectAgent.Create(Guid.NewGuid(), agentId);
        var second = ProjectAgent.Create(Guid.NewGuid(), agentId);

        var firstTool = first.AssignTool(toolId);
        var secondTool = second.AssignTool(toolId);

        Assert.Equal(ToolStatus.Disabled, firstTool.Status);
        Assert.Equal(first.Id, firstTool.ProjectAgentId);

        first.SetToolStatus(toolId, true);

        Assert.Equal(ToolStatus.Active, firstTool.Status);
        Assert.Equal(ToolStatus.Disabled, secondTool.Status);

        first.RemoveTool(toolId);

        Assert.Empty(first.Tools);
        Assert.Single(second.Tools);
    }

    [Fact]
    public void Assignment_rejects_duplicates_and_invalid_tools()
    {
        var assignment = ProjectAgent.Create(Guid.NewGuid(), Guid.NewGuid());
        var toolId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => assignment.AssignTool(Guid.Empty));
        assignment.AssignTool(toolId);

        Assert.Throws<InvalidOperationException>(() => assignment.AssignTool(toolId));
        Assert.Throws<InvalidOperationException>(() => assignment.SetToolStatus(Guid.NewGuid(), true));
        Assert.Throws<InvalidOperationException>(() => assignment.RemoveTool(Guid.NewGuid()));
    }
}
