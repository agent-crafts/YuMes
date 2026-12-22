using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Tests.Entities;

public class AgentTests
{
    [Fact]
    public void Only_department_roles_are_defined_with_stable_values()
    {
        Assert.Equal(new[] { 8, 9, 10, 11, 12, 13 }, Enum.GetValues<AgentRole>().Select(role => (int)role));
        foreach (var role in Enum.GetValues<AgentRole>())
        {
            Assert.Equal(role, Agent.Create("Test agent", role, null, Guid.NewGuid()).Role);
            Assert.False(string.IsNullOrWhiteSpace(role.GetDisplayName()));
            Assert.NotEqual("agents", role.GetIconName());
        }

        Assert.Equal("server-cog", AgentRole.DevOpsEngineer.GetIconName());

        for (var value = 0; value <= 7; value++)
            Assert.Throws<ArgumentOutOfRangeException>(() => Agent.Create("Legacy agent", (AgentRole)value, null, Guid.NewGuid()));
    }

    [Fact]
    public void Update_validates_all_fields_before_mutating_the_agent()
    {
        var agent = Agent.Create("  Mira  ", AgentRole.ProductManager, "Draft a plan.", Guid.NewGuid());
        Assert.Equal("Mira", agent.Name);

        Assert.Throws<ArgumentOutOfRangeException>(() => agent.Update("Other name", (AgentRole)100, null, agent.DepartmentId));
        Assert.Equal("Mira", agent.Name);
        Assert.Null(agent.UpdatedAtUtc);

        agent.Update("Mira Chen", AgentRole.ProductManager, "  Draft and review a plan.  ", agent.DepartmentId);
        Assert.Equal("Mira Chen", agent.Name);
        Assert.Equal("Draft and review a plan.", agent.Description);
        Assert.True(agent.IsActive);
        Assert.NotNull(agent.UpdatedAtUtc);
    }

    [Fact]
    public void Department_is_required_and_can_be_reassigned()
    {
        Assert.Throws<ArgumentException>(() => Agent.Create("Mira", AgentRole.ProductManager, null, Guid.Empty));
        var department = Guid.NewGuid();
        var agent = Agent.Create("Mira", AgentRole.ProductManager, null, department);
        Assert.Equal(department, agent.DepartmentId);

        Assert.Throws<ArgumentException>(() => agent.Update("Changed", AgentRole.SoftwareEngineer, null, Guid.Empty));
        Assert.Equal(department, agent.DepartmentId);
        Assert.Equal("Mira", agent.Name);
        Assert.Equal(AgentRole.ProductManager, agent.Role);

        var destination = Guid.NewGuid();
        agent.Update(agent.Name, agent.Role, agent.Description, destination);
        Assert.Equal(destination, agent.DepartmentId);
    }

    [Fact]
    public void Soft_delete_retains_the_record_and_prevents_edits()
    {
        var agent = Agent.Create("Mira", AgentRole.ProductManager, null, Guid.NewGuid());
        var draft = agent.AddDraft("Draft a plan.", "test-model", 0.20m);
        agent.SoftDelete();
        var deletedAt = agent.UpdatedAtUtc;
        Assert.False(agent.IsActive);
        Assert.NotNull(deletedAt);

        agent.SoftDelete();
        Assert.False(agent.IsActive);
        Assert.Equal(deletedAt, agent.UpdatedAtUtc);
        Assert.Equal("Mira", agent.Name);
        Assert.Throws<InvalidOperationException>(() => agent.Update("Other", AgentRole.ProductManager, null, agent.DepartmentId));
        Assert.False(agent.CanActivate(draft));
        Assert.Same(draft, Assert.Single(agent.Versions));
    }

    [Fact]
    public void Project_availability_is_independent_and_preserves_status_values()
    {
        var agent = Agent.Create("Mira", AgentRole.ProductManager, null, Guid.NewGuid());
        var first = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var second = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        Assert.Equal(0, (int)AgentStatus.Active);
        Assert.Equal(1, (int)AgentStatus.Disabled);
        Assert.Equal(AgentStatus.Disabled, first.Status);
        first.Enable();
        Assert.Equal(AgentStatus.Active, first.Status);
        Assert.Equal(AgentStatus.Disabled, second.Status);
        var updated = first.UpdatedAtUtc;
        first.Enable();
        Assert.Equal(updated, first.UpdatedAtUtc);
        first.Disable();
        Assert.Equal(AgentStatus.Disabled, first.Status);
        Assert.True(agent.IsActive);
        Assert.Throws<ArgumentException>(() => ProjectAgent.Create(Guid.Empty, agent.Id));
        Assert.Throws<ArgumentException>(() => ProjectAgent.Create(first.ProjectId, Guid.Empty));
    }

    [Fact]
    public void Publishing_archives_the_previous_version_and_freezes_its_settings()
    {
        var agent = Agent.Create("Mira", AgentRole.ProductManager, null, Guid.NewGuid());
        var first = agent.AddDraft("Draft a plan.", "test-model", 0.20m);
        Assert.Throws<ArgumentOutOfRangeException>(() => agent.AddDraft("Other", "test-model", 0.123m));
        agent.Activate(first);
        var second = agent.AddDraft("Review the plan.", "test-model", 0.20m);
        Assert.Equal(2, second.VersionNumber);
        var assignment = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        Assert.Equal(AgentStatus.Disabled, assignment.Status);
        Assert.True(agent.CanActivate(second));
        agent.Activate(second);
        Assert.Equal(AgentVersionStatus.Archived, first.Status);
        Assert.NotNull(first.ActivatedAtUtc);
        Assert.Equal(AgentVersionStatus.Active, second.Status);
        Assert.Equal(AgentStatus.Disabled, assignment.Status);
        Assert.Throws<InvalidOperationException>(() => agent.UpdateDraft(first, "Other", "test-model", 0.20m));
    }
}