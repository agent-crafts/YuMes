using YuMes.Application.Conversations.Enums;

namespace YuMes.Application.Tests.Conversations;

public class ConversationProjectValidationTests
{
    [Fact]
    public async Task Create_rejects_missing_mismatched_and_unauthorized_projects_without_persisting()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);

        var missing = await world.Create(agent.Id, null);
        var mismatched = await world.Create(agent.Id, Guid.NewGuid());
        world.CanManageProject = false;
        var unauthorized = await world.Create(agent.Id, world.ProjectId);

        Assert.All(
            new[] { missing.Status, mismatched.Status, unauthorized.Status },
            status => Assert.Equal(ConversationStatus.ProjectChanged, status));
        Assert.Empty(world.Stored);
        Assert.Equal(0, world.Commits);
    }

    [Fact]
    public async Task Upgrade_rejects_invalid_project_targets_without_creating_a_conversation()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        var sourceId = (await world.Create(agent.Id)).ConversationId!.Value;
        var assignment = world.Assignment(agent);
        assignment.Activate(assignment.AddDraft("New instructions", "new-model", 0.3m));
        var commitsBefore = world.Commits;

        var missing = await world.Upgrade(agent.Id, sourceId, null);
        var mismatched = await world.Upgrade(agent.Id, sourceId, Guid.NewGuid());
        world.CanManageProject = false;
        var unauthorized = await world.Upgrade(agent.Id, sourceId, world.ProjectId);

        Assert.All(
            new[] { missing.Status, mismatched.Status, unauthorized.Status },
            status => Assert.Equal(ConversationStatus.ProjectChanged, status));
        Assert.Single(world.Stored);
        Assert.Equal(commitsBefore, world.Commits);
    }

    [Fact]
    public async Task Turn_rejects_invalid_project_targets_before_claiming_or_executing()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        var conversationId = (await world.Create(agent.Id)).ConversationId!.Value;
        world.SeedTurn(conversationId, "earlier question", "earlier answer");
        var commitsBefore = world.Commits;

        var missing = await world.RunTurn(agent.Id, conversationId, "question", null);
        var mismatched = await world.RunTurn(agent.Id, conversationId, "question", Guid.NewGuid());
        world.CanManageProject = false;
        var unauthorized = await world.RunTurn(agent.Id, conversationId, "question", world.ProjectId);

        Assert.All(
            new[] { missing.Status, mismatched.Status, unauthorized.Status },
            status => Assert.Equal(ConversationStatus.ProjectChanged, status));
        Assert.Empty(world.ActiveTurns);
        Assert.Empty(world.Runtime.Requests);
        Assert.Equal(
            new[] { "earlier question", "earlier answer" },
            world.HistoryOf(conversationId).Select(m => m.Content));
        Assert.Equal(commitsBefore, world.Commits);
    }
}
