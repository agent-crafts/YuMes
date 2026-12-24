using YuMes.Application.Conversations.Enums;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tests.Conversations;

public class ConversationUpgradeTests
{
    [Fact]
    public async Task Detail_reports_no_newer_version_until_one_is_published()
    {
        var (world, agent, id) = await StartAsync();

        var before = (await world.Get(agent.Id, id)).Conversation!;
        Publish(world, agent, "newer-model");
        var after = (await world.Get(agent.Id, id)).Conversation!;

        Assert.Null(before.NewerVersion);
        Assert.Equal(2, after.NewerVersion!.Number);
        Assert.Equal("newer-model", after.NewerVersion.Model);
        Assert.Equal(1, after.Version.Number);
    }

    [Fact]
    public async Task Upgrade_creates_a_new_conversation_on_the_latest_version_and_leaves_the_original_untouched()
    {
        var (world, agent, id) = await StartAsync();
        var original = world.Stored.Single();
        world.Seed(original.Id, ConversationMessageRole.User, "question");
        world.Seed(original.Id, ConversationMessageRole.Assistant, "answer");
        var originalVersion = original.ProjectAgentVersionId;
        var updatedBefore = original.UpdatedAtUtc;
        var newer = Publish(world, agent, "newer-model");

        var result = await world.Upgrade(agent.Id, id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.NotEqual(id, result.ConversationId);
        Assert.Equal(newer.Id, result.ProjectAgentVersionId);
        Assert.Equal(2, result.VersionNumber);
        Assert.Equal(2, world.Stored.Count);
        var created = world.Stored.Single(c => c.Id == result.ConversationId);
        Assert.Equal(world.Caller!.Id, created.OwnerUserId);
        Assert.Equal(newer.Id, created.ProjectAgentVersionId);
        Assert.Empty(world.HistoryOf(created.Id)); // no history is transferred
        Assert.Equal(originalVersion, original.ProjectAgentVersionId);
        Assert.Equal(new[] { "question", "answer" }, world.HistoryOf(original.Id).Select(m => m.Content));
        Assert.Equal(updatedBefore, original.UpdatedAtUtc);
    }

    [Fact]
    public async Task Existing_conversations_stay_pinned_and_keep_running_on_their_version()
    {
        var (world, agent, id) = await StartAsync();
        var pinned = world.ActiveVersion(agent);
        Publish(world, agent, "newer-model");

        var turn = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.Succeeded, turn.Status);
        Assert.Equal(pinned.Id, turn.ProjectAgentVersionId);
        Assert.Equal(pinned.Model, world.Runtime.Requests.Single().Agent.Model);
        Assert.Equal(pinned.Id, world.Stored.Single().ProjectAgentVersionId);
    }

    [Fact]
    public async Task Upgrade_is_refused_when_the_conversation_already_uses_the_latest_version()
    {
        var (world, agent, id) = await StartAsync();

        var result = await world.Upgrade(agent.Id, id);

        Assert.Equal(ConversationStatus.UpToDate, result.Status);
        Assert.Single(world.Stored);
    }

    [Fact]
    public async Task Upgrading_twice_from_the_same_source_is_safe_and_the_new_conversation_is_up_to_date()
    {
        var (world, agent, id) = await StartAsync();
        Publish(world, agent, "newer-model");

        var first = await world.Upgrade(agent.Id, id);
        var again = await world.Upgrade(agent.Id, first.ConversationId!.Value);

        Assert.Equal(ConversationStatus.Succeeded, first.Status);
        Assert.Equal(ConversationStatus.UpToDate, again.Status);
        Assert.Equal(2, world.Stored.Count);
    }

    [Fact]
    public async Task Upgrade_is_refused_after_a_rollback_to_an_older_version()
    {
        var (world, agent, id) = await StartAsync();
        var assignment = world.Assignment(agent);
        var first = world.ActiveVersion(agent);
        assignment.Activate(assignment.AddDraft("Second", "newer-model", 0.3m));
        var upgraded = await world.Upgrade(agent.Id, id);
        assignment.Activate(first); // rollback: the active version is older than the second conversation's version

        var rolledBack = await world.Upgrade(agent.Id, upgraded.ConversationId!.Value);

        Assert.Equal(ConversationStatus.UpToDate, rolledBack.Status);
    }

    [Fact]
    public async Task Unavailable_callers_and_foreign_conversations_get_not_found_and_create_nothing()
    {
        var (world, agent, id) = await StartAsync();
        Publish(world, agent, "newer-model");
        var otherAgent = world.AddAgent();
        var owner = world.Caller!;

        world.SignIn(world.AddMember());
        var foreign = await world.Upgrade(agent.Id, id);
        world.SignIn(world.AddUser());
        var outsider = await world.Upgrade(agent.Id, id);
        world.SignIn(owner);
        var missing = await world.Upgrade(agent.Id, Guid.NewGuid());
        var wrongAgent = await world.Upgrade(otherAgent.Id, id);
        var noAgent = await world.Upgrade(Guid.Empty, id);

        Assert.All(
            new[] { foreign, outsider, missing, wrongAgent, noAgent },
            result => Assert.Equal(ConversationStatus.NotFound, result.Status));
        Assert.Single(world.Stored);
    }

    [Fact]
    public async Task Upgrade_is_denied_after_access_is_revoked()
    {
        var (world, agent, id) = await StartAsync();
        Publish(world, agent, "newer-model");
        world.Assignment(agent).Disable();

        var result = await world.Upgrade(agent.Id, id);

        Assert.Equal(ConversationStatus.NotFound, result.Status);
        Assert.Single(world.Stored);
    }

    [Fact]
    public async Task Persistence_conflicts_are_reported_and_leave_the_source_conversation_unchanged()
    {
        var (world, agent, id) = await StartAsync();
        Publish(world, agent, "newer-model");
        world.FailNextSave = true;

        var result = await world.Upgrade(agent.Id, id);

        Assert.Equal(ConversationStatus.Conflict, result.Status);
        Assert.Equal(id, world.Stored.First().Id);
        Assert.Empty(world.HistoryOf(world.Stored.First().Id));
    }

    private static YuMes.Domain.Entities.ProjectAgentVersion Publish(
        ConversationWorld world,
        YuMes.Domain.Entities.Agent agent,
        string model)
    {
        var assignment = world.Assignment(agent);
        var version = assignment.AddDraft("Newer instructions", model, 0.3m);
        assignment.Activate(version);
        return version;
    }

    private static async Task<(ConversationWorld World, YuMes.Domain.Entities.Agent Agent, Guid Id)> StartAsync()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        var created = await world.Create(agent.Id);

        return (world, agent, created.ConversationId!.Value);
    }
}
