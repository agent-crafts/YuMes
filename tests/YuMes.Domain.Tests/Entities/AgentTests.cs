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
            Assert.Equal(role, Agent.Create("Test agent", role, null).Role);
            Assert.False(string.IsNullOrWhiteSpace(role.GetDisplayName()));
            Assert.NotEqual("agents", role.GetIconName());
        }

        Assert.Equal("server-cog", AgentRole.DevOpsEngineer.GetIconName());

        for (var value = 0; value <= 7; value++)
            Assert.Throws<ArgumentOutOfRangeException>(() => Agent.Create("Legacy agent", (AgentRole)value, null));
    }

    [Fact]
    public void Update_validates_all_fields_before_mutating_the_agent()
    {
        var agent = Agent.Create("  Mira  ", AgentRole.ProductManager, "Draft a plan.");
        Assert.Equal("Mira", agent.Name);

        Assert.Throws<ArgumentOutOfRangeException>(() => agent.Update("Other name", (AgentRole)100, null, AgentStatus.Active));
        Assert.Equal("Mira", agent.Name);
        Assert.Null(agent.UpdatedAtUtc);

        agent.Update("Mira Chen", AgentRole.ProductManager, "  Draft and review a plan.  ", AgentStatus.Disabled);
        Assert.Equal("Mira Chen", agent.Name);
        Assert.Equal("Draft and review a plan.", agent.Description);
        Assert.Equal(AgentStatus.Disabled, agent.Status);
        Assert.NotNull(agent.UpdatedAtUtc);
    }

    [Fact]
    public void Soft_delete_retains_the_record_and_prevents_edits()
    {
        var agent = Agent.Create("Mira", AgentRole.ProductManager, null);
        var draft = agent.AddDraft("Draft a plan.", "test-model", 0.20m);
        agent.SoftDelete();
        var deletedAt = agent.DeletedAtUtc;
        Assert.NotNull(deletedAt);
        Assert.Equal(deletedAt, agent.UpdatedAtUtc);

        agent.SoftDelete();
        Assert.Equal(deletedAt, agent.DeletedAtUtc);
        Assert.Equal("Mira", agent.Name);
        Assert.Throws<InvalidOperationException>(() => agent.Update("Other", AgentRole.ProductManager, null, AgentStatus.Active));
        Assert.False(agent.CanActivate(draft));
        Assert.Same(draft, Assert.Single(agent.Versions));
    }

    [Fact]
    public void Publishing_archives_the_previous_version_and_freezes_its_settings()
    {
        var agent = Agent.Create("Mira", AgentRole.ProductManager, null);
        var first = agent.AddDraft("Draft a plan.", "test-model", 0.20m);
        Assert.Throws<ArgumentOutOfRangeException>(() => agent.AddDraft("Other", "test-model", 0.123m));
        agent.Activate(first);
        var second = agent.AddDraft("Review the plan.", "test-model", 0.20m);
        Assert.Equal(2, second.VersionNumber);
        agent.Update("Mira", AgentRole.ProductManager, null, AgentStatus.Disabled);
        Assert.Throws<InvalidOperationException>(() => agent.Activate(second));
        agent.Update("Mira", AgentRole.ProductManager, null, AgentStatus.Active);
        agent.Activate(second);
        Assert.Equal(AgentVersionStatus.Archived, first.Status);
        Assert.NotNull(first.ActivatedAtUtc);
        Assert.Equal(AgentVersionStatus.Active, second.Status);
        Assert.Throws<InvalidOperationException>(() => agent.UpdateDraft(first, "Other", "test-model", 0.20m));
    }
}