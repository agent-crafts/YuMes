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
    public void Only_the_active_configured_newer_version_of_the_same_assignment_supersedes_a_pinned_one()
    {
        var agent = Agent.Create("Architect", null, Guid.NewGuid());
        var source = agent.AddDraft("Base instructions", "model", 0.2m);
        agent.Activate(source);
        var assignment = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var first = assignment.InitializeVersion(source);
        var second = assignment.AddDraft("Second", "model", 0.3m);

        Assert.False(second.Supersedes(first)); // a draft never supersedes

        assignment.Activate(second);
        var third = assignment.AddDraft("Third", "model", 0.3m);

        Assert.True(second.Supersedes(first));
        Assert.False(first.Supersedes(second)); // archived versions never supersede
        Assert.False(second.Supersedes(second)); // equal numbers do not
        Assert.False(third.Supersedes(second)); // drafts are not publications

        assignment.Activate(first); // rollback: the active version is now older than the second
        Assert.False(first.Supersedes(second));

        var other = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var foreign = other.InitializeVersion(source);
        Assert.False(foreign.Supersedes(first)); // other assignments never do
        Assert.Throws<ArgumentNullException>(() => second.Supersedes(null!));
    }
}
