using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Tests.Entities;

public class ProjectAgentVersionTests
{
    [Fact]
    public void Projects_have_independent_versions_and_catalog_remains_unchanged()
    {
        var agent = Agent.Create("Architect", null, Guid.NewGuid());
        var source = agent.AddDraft("Base instructions", "model", 0.2m);
        agent.Activate(source);
        var first = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var second = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var initial = first.InitializeVersion(source);
        var other = second.InitializeVersion(source);
        var draft = first.AddDraft("Custom instructions", "model", 0.4m);
        first.Activate(draft);

        Assert.Equal(source.Id, initial.SourceCatalogVersionId);
        Assert.Equal(1, initial.VersionNumber);
        Assert.Equal(2, draft.VersionNumber);
        Assert.Equal(AgentVersionStatus.Archived, initial.Status);
        Assert.Equal(AgentVersionStatus.Active, other.Status);
        Assert.Equal(AgentVersionStatus.Active, source.Status);
        Assert.Throws<InvalidOperationException>(() => second.Activate(draft));
        first.Activate(initial);

        Assert.Equal(AgentVersionStatus.Active, initial.Status);
        Assert.Throws<InvalidOperationException>(() => first.InitializeVersion(source));
    }

    [Fact]
    public void Initialization_rejects_draft_and_unrelated_catalog_version()
    {
        var agent = Agent.Create("Architect", null, Guid.NewGuid());
        var draft = agent.AddDraft("Base", "model", 0.2m);
        var assignment = ProjectAgent.Create(Guid.NewGuid(), agent.Id);

        Assert.Throws<ArgumentException>(() => assignment.InitializeVersion(draft));
        agent.Activate(draft);
        var other = ProjectAgent.Create(Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => other.InitializeVersion(draft));
    }

    [Fact]
    public void Only_the_active_configured_newer_version_of_the_same_assignment_can_upgrade_from_an_older_one()
    {
        var agent = Agent.Create("Architect", null, Guid.NewGuid());
        var source = agent.AddDraft("Base instructions", "model", 0.2m);
        agent.Activate(source);
        var assignment = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var first = assignment.InitializeVersion(source);
        var second = assignment.AddDraft("Second", "model", 0.3m);

        Assert.False(second.CanUpgradeFrom(first)); // a draft is never an upgrade target

        assignment.Activate(second);
        var third = assignment.AddDraft("Third", "model", 0.3m);

        Assert.True(second.CanUpgradeFrom(first));
        Assert.False(first.CanUpgradeFrom(second)); // archived versions are never upgrade targets
        Assert.False(second.CanUpgradeFrom(second)); // equal numbers do not
        Assert.False(third.CanUpgradeFrom(second)); // drafts are not publications

        assignment.Activate(first); // rollback: the active version is now older than the second
        Assert.False(first.CanUpgradeFrom(second));

        var other = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var foreign = other.InitializeVersion(source);
        Assert.False(foreign.CanUpgradeFrom(first)); // other assignments are never upgrade targets
        Assert.Throws<ArgumentNullException>(() => second.CanUpgradeFrom(null!));
    }

    [Fact]
    public void Blank_persisted_model_identifiers_are_not_configured()
    {
        var agent = Agent.Create("Architect", null, Guid.NewGuid());
        var source = agent.AddDraft("Source", "model", 0.2m);
        agent.Activate(source);
        var catalogVersion = agent.AddDraft("Instructions", "model", 0.2m);
        var assignment = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        assignment.InitializeVersion(source);
        var projectVersion = assignment.AddDraft("Instructions", "model", 0.2m);

        typeof(AgentVersion).GetProperty(nameof(AgentVersion.Model))!.SetValue(catalogVersion, " ");
        typeof(ProjectAgentVersion).GetProperty(nameof(ProjectAgentVersion.Model))!.SetValue(projectVersion, "");

        Assert.False(catalogVersion.HasConfiguredModel);
        Assert.False(agent.CanActivate(catalogVersion));
        Assert.False(projectVersion.HasConfiguredModel);
        Assert.Throws<InvalidOperationException>(() => assignment.Activate(projectVersion));
    }

    [Theory]
    [InlineData("model\nidentifier")]
    [InlineData("model\tidentifier")]
    public void Project_draft_creation_rejects_control_characters_in_model_identifiers(string model)
    {
        var agent = Agent.Create("Architect", null, Guid.NewGuid());
        var source = agent.AddDraft("Source", "model", 0.2m);
        agent.Activate(source);
        var assignment = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        assignment.InitializeVersion(source);

        Assert.Throws<ArgumentException>(() => assignment.AddDraft("Instructions", model, 0.2m));
    }
}
