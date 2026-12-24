using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Tests.Entities;

public class AgentTests
{
    [Fact]
    public void Update_validates_all_fields_before_mutating_the_agent()
    {
        var agent = Agent.Create("  Mira  ", "Draft a plan.", Guid.NewGuid());
        Assert.Equal("Mira", agent.Name);

        Assert.Throws<ArgumentException>(() => agent.Update("Other name", new string('x', Agent.DescriptionLimit + 1), Guid.NewGuid()));
        Assert.Equal("Draft a plan.", agent.Description);
        Assert.Equal("Mira", agent.Name);
        Assert.Null(agent.UpdatedAtUtc);

        agent.Update("Mira Chen", "  Draft and review a plan.  ", agent.DisciplineId);
        Assert.Equal("Mira Chen", agent.Name);
        Assert.Equal("Draft and review a plan.", agent.Description);
        Assert.True(agent.IsActive);
        Assert.NotNull(agent.UpdatedAtUtc);
    }

    [Fact]
    public void Discipline_is_required_and_can_be_reassigned()
    {
        Assert.Throws<ArgumentException>(() => Agent.Create("Mira", null, Guid.Empty));
        var discipline = Guid.NewGuid();
        var agent = Agent.Create("Mira", null, discipline);
        Assert.Equal(discipline, agent.DisciplineId);

        Assert.Throws<ArgumentException>(() => agent.Update("Changed", null, Guid.Empty));
        Assert.Equal(discipline, agent.DisciplineId);
        Assert.Equal("Mira", agent.Name);

        var destination = Guid.NewGuid();
        agent.Update(agent.Name, agent.Description, destination);
        Assert.Equal(destination, agent.DisciplineId);
    }

    [Fact]
    public void Soft_delete_retains_the_record_and_prevents_edits()
    {
        var agent = Agent.Create("Mira", null, Guid.NewGuid());
        var draft = agent.AddDraft("Draft a plan.", "test-model", 0.20m);
        agent.SoftDelete();
        var deletedAt = agent.UpdatedAtUtc;
        Assert.False(agent.IsActive);
        Assert.NotNull(deletedAt);

        agent.SoftDelete();
        Assert.False(agent.IsActive);
        Assert.Equal(deletedAt, agent.UpdatedAtUtc);
        Assert.Equal("Mira", agent.Name);
        Assert.Throws<InvalidOperationException>(() => agent.Update("Other", null, agent.DisciplineId));
        Assert.False(agent.CanActivate(draft));
        Assert.Same(draft, Assert.Single(agent.Versions));
    }

    [Fact]
    public void Project_availability_is_independent_and_preserves_status_values()
    {
        var agent = Agent.Create("Mira", null, Guid.NewGuid());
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
        var agent = Agent.Create("Mira", null, Guid.NewGuid());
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

    [Fact]
    public void Draft_updates_validate_all_settings_before_mutation_and_stop_after_activation()
    {
        var agent = Agent.Create("Mira", null, Guid.NewGuid());
        var draft = agent.AddDraft("Initial instructions.", "initial-model", 0.20m);

        Assert.Throws<ArgumentException>(() => agent.UpdateDraft(draft, "Updated instructions.", " ", 0.40m));
        Assert.Throws<ArgumentOutOfRangeException>(() => agent.UpdateDraft(draft, "Updated instructions.", "next-model", 1.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => agent.UpdateDraft(draft, "Updated instructions.", "next-model", 0.201m));

        Assert.Equal("Initial instructions.", draft.Instructions);
        Assert.Equal("initial-model", draft.Model);
        Assert.Equal(0.20m, draft.Temperature);
        Assert.Null(draft.UpdatedAtUtc);

        agent.UpdateDraft(draft, "Updated instructions.", "next-model", 0.40m);
        Assert.Equal("Updated instructions.", draft.Instructions);
        Assert.Equal("next-model", draft.Model);
        Assert.Equal(0.40m, draft.Temperature);
        Assert.NotNull(draft.UpdatedAtUtc);

        agent.Activate(draft);
        Assert.Throws<InvalidOperationException>(() => agent.UpdateDraft(draft, "Changed after activation.", "other-model", 0.60m));
        Assert.Equal("Updated instructions.", draft.Instructions);
        Assert.Equal("next-model", draft.Model);
        Assert.Equal(0.40m, draft.Temperature);
    }

    [Theory]
    [InlineData("model\nidentifier")]
    [InlineData("model\tidentifier")]
    public void Draft_creation_rejects_control_characters_in_model_identifiers(string model)
    {
        var agent = Agent.Create("Mira", null, Guid.NewGuid());

        Assert.Throws<ArgumentException>(() => agent.AddDraft("Instructions", model, 0.20m));
    }

    [Fact]
    public void Versions_are_monotonic_and_archived_versions_can_be_reactivated()
    {
        var agent = Agent.Create("Mira", null, Guid.NewGuid());
        var first = agent.AddDraft("First instructions.", "first-model", 0.20m);
        agent.Activate(first);

        var second = agent.AddDraft("Second instructions.", "second-model", 0.40m);
        agent.Activate(second);
        Assert.Equal(AgentVersionStatus.Archived, first.Status);
        Assert.Equal(AgentVersionStatus.Active, second.Status);

        var third = agent.AddDraft("Third instructions.", "third-model", 0.60m);
        Assert.Equal(3, third.VersionNumber);

        Assert.True(agent.CanActivate(first));
        agent.Activate(first);

        Assert.Equal(AgentVersionStatus.Active, first.Status);
        Assert.Equal(AgentVersionStatus.Archived, second.Status);
        Assert.Equal(AgentVersionStatus.Draft, third.Status);
        Assert.Equal(1, agent.Versions.Count(version => version.Status == AgentVersionStatus.Active));
        Assert.Equal("First instructions.", first.Instructions);
        Assert.Equal("first-model", first.Model);
        Assert.Equal(0.20m, first.Temperature);
    }

}