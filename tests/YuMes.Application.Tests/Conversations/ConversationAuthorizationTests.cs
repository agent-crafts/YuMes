using YuMes.Application.Conversations.Commands;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tests.Conversations;

public class ConversationAuthorizationTests
{
    [Fact]
    public async Task Member_creates_a_conversation_owned_by_the_authenticated_user_on_the_active_version()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);

        var result = await world.Create(agent.Id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        var stored = Assert.Single(world.Stored);
        Assert.Equal(member.Id, stored.OwnerUserId);
        Assert.Equal(result.ConversationId, stored.Id);
        Assert.Equal(world.ActiveVersion(agent).Id, stored.ProjectAgentVersionId);
        Assert.Equal(stored.ProjectAgentVersionId, result.ProjectAgentVersionId);
        Assert.Equal(1, world.Commits);
    }

    [Fact]
    public async Task Owner_user_can_create_without_explicit_project_membership()
    {
        var world = new ConversationWorld();
        var owner = world.AddOwner();
        var agent = world.AddAgent();
        world.SignIn(owner);

        var result = await world.Create(agent.Id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
    }

    [Fact]
    public async Task Creation_after_a_newer_publication_uses_the_new_version_and_keeps_existing_associations()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        var first = await world.Create(agent.Id);
        var originalVersion = world.ActiveVersion(agent);

        var assignment = world.Assignment(agent);
        var newer = assignment.AddDraft("Newer instructions", "model", 0.3m);
        assignment.Activate(newer);
        var second = await world.Create(agent.Id);
        var reread = await world.Get(agent.Id, first.ConversationId!.Value);

        Assert.Equal(newer.Id, second.ProjectAgentVersionId);
        Assert.NotEqual(originalVersion.Id, newer.Id);
        Assert.Equal(originalVersion.Id, first.ProjectAgentVersionId);
        Assert.Equal(originalVersion.Id, reread.Conversation!.ProjectAgentVersionId);
        Assert.Equal(originalVersion.VersionNumber, reread.Conversation.Version.Number);
        Assert.Equal(newer.VersionNumber, (await world.Get(agent.Id, second.ConversationId!.Value)).Conversation!.Version.Number);

        var listed = await world.List(agent.Id);
        var listedOriginal = Assert.Single(listed.Items, item => item.ProjectAgentVersionId == originalVersion.Id);
        var listedNewer = Assert.Single(listed.Items, item => item.ProjectAgentVersionId == newer.Id);
        Assert.Equal(originalVersion.VersionNumber, listedOriginal.Version!.Number);
        Assert.Equal(newer.VersionNumber, listedNewer.Version!.Number);
        Assert.Equal(originalVersion.Model, listedOriginal.Version.Model);
        Assert.Equal(originalVersion.Model, reread.Conversation.Version.Model);
        Assert.Equal(newer.Model, listedNewer.Version.Model);
    }

    [Fact]
    public async Task Creation_is_unavailable_when_the_agent_has_no_active_configured_version()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent(initializeVersion: false);
        world.SignIn(member);

        var result = await world.Create(agent.Id);

        Assert.Equal(ConversationStatus.Unavailable, result.Status);
        Assert.Null(result.ConversationId);
        Assert.Empty(world.Stored);
    }

    [Fact]
    public async Task Creation_is_denied_without_membership_a_project_context_or_a_known_agent()
    {
        var world = new ConversationWorld();
        var outsider = world.AddUser();
        var member = world.AddMember();
        var agent = world.AddAgent();

        world.SignIn(outsider);
        Assert.Equal(ConversationStatus.NotFound, (await world.Create(agent.Id)).Status);

        world.SignIn(member);
        Assert.Equal(ConversationStatus.NotFound, (await world.Create(Guid.NewGuid())).Status);
        Assert.Equal(ConversationStatus.NotFound, (await world.Create(Guid.Empty)).Status);

        world.Context.ProjectId = null;
        Assert.Equal(ConversationStatus.ProjectChanged, (await world.Create(agent.Id)).Status);

        world.Context.ProjectId = world.ProjectId;
        world.Context.UserId = null;
        Assert.Equal(ConversationStatus.ProjectChanged, (await world.Create(agent.Id)).Status);

        Assert.Empty(world.Stored);
        Assert.Equal(0, world.Commits);
    }

    [Fact]
    public async Task Owner_reads_their_conversation_with_messages_in_sequence_order()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        var id = (await world.Create(agent.Id)).ConversationId!.Value;
        var conversation = world.Stored.Single();
        world.Seed(conversation.Id, ConversationMessageRole.User, "question");
        world.Seed(conversation.Id, ConversationMessageRole.Assistant, "answer");

        var result = await world.Get(agent.Id, id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        var detail = Assert.IsType<YuMes.Application.Conversations.Models.ConversationDetail>(result.Conversation);
        Assert.Equal(agent.Id, detail.AgentId);
        Assert.Equal(new[] { 1, 2 }, detail.Messages.Select(m => m.Sequence));
        Assert.Equal(new[] { "question", "answer" }, detail.Messages.Select(m => m.Content));
    }

    [Fact]
    public async Task Another_users_conversation_is_indistinguishable_from_a_missing_one()
    {
        var world = new ConversationWorld();
        var owner = world.AddMember();
        var other = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(owner);
        var id = (await world.Create(agent.Id)).ConversationId!.Value;
        world.Seed(world.Stored.Single().Id, ConversationMessageRole.User, "private content");

        world.SignIn(other);
        var foreign = await world.Get(agent.Id, id);
        var missing = await world.Get(agent.Id, Guid.NewGuid());

        Assert.Equal(ConversationStatus.NotFound, foreign.Status);
        Assert.Equal(missing, foreign);
        Assert.Null(foreign.Conversation);
        Assert.Empty((await world.List(agent.Id)).Items);
    }

    [Fact]
    public async Task Conversation_is_not_readable_through_another_agent_or_project()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        var otherAgent = world.AddAgent();
        world.SignIn(member);
        var id = (await world.Create(agent.Id)).ConversationId!.Value;

        Assert.Equal(ConversationStatus.NotFound, (await world.Get(otherAgent.Id, id)).Status);
        Assert.Empty((await world.List(otherAgent.Id)).Items);

        var otherProject = world.AddProject(member);
        world.AddAgent(otherProject, agent);
        world.Context.ProjectId = otherProject;

        Assert.Equal(ConversationStatus.NotFound, (await world.Get(agent.Id, id)).Status);
        Assert.Empty((await world.List(agent.Id)).Items);
    }

    [Theory]
    [InlineData("membership")]
    [InlineData("agent")]
    [InlineData("user")]
    [InlineData("project")]
    public async Task Revoked_access_denies_every_operation_and_exposes_no_metadata(string revoked)
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        var id = (await world.Create(agent.Id)).ConversationId!.Value;
        Assert.Single((await world.List(agent.Id)).Items);

        switch (revoked)
        {
            case "membership":
                world.RemoveMember(member);
                break;
            case "agent":
                world.Assignment(agent).Disable();
                break;
            case "project":
                world.DeactivateProject();
                break;
            default:
                member.Deactivate();
                break;
        }

        var get = await world.Get(agent.Id, id);
        var list = await world.List(agent.Id);
        var create = await world.Create(agent.Id);

        Assert.Equal(ConversationStatus.NotFound, get.Status);
        Assert.Null(get.Conversation);
        Assert.Equal(ConversationStatus.NotFound, list.Status);
        Assert.Empty(list.Items);
        Assert.Equal(
            revoked is "user" or "project" ? ConversationStatus.ProjectChanged : ConversationStatus.NotFound,
            create.Status);
        if (revoked == "project")
        {
            Assert.Equal(ConversationStatus.NotFound, (await world.History(agent.Id, id)).Status);
            Assert.Equal(ConversationStatus.ProjectChanged, (await world.RunTurn(agent.Id, id, "question")).Status);
            Assert.Equal(ConversationStatus.ProjectChanged, (await world.Upgrade(agent.Id, id)).Status);
            Assert.Empty(world.Runtime.Requests);
        }

        Assert.Single(world.Stored);
    }

    [Fact]
    public async Task Listing_returns_only_the_callers_conversations_for_the_requested_agent()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var other = world.AddMember();
        var agent = world.AddAgent();
        var otherAgent = world.AddAgent();
        world.SignIn(member);
        var first = (await world.Create(agent.Id)).ConversationId!.Value;
        var second = (await world.Create(agent.Id)).ConversationId!.Value;
        await world.Create(otherAgent.Id);
        world.SignIn(other);
        await world.Create(agent.Id);
        world.SignIn(member);
        world.Seed(first, ConversationMessageRole.User, "hello");

        var result = await world.List(agent.Id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.Equal(new[] { first, second }.Order(), result.Items.Select(i => i.Id).Order());
        Assert.Equal(1, result.Items.Single(i => i.Id == first).MessageCount);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 0)]
    [InlineData(0, 101)]
    public async Task Listing_rejects_invalid_paging(int skip, int take)
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);

        var result = await world.List(agent.Id, skip, take);

        Assert.Equal(ConversationStatus.InvalidInput, result.Status);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Cancellation_token_is_passed_to_every_repository_call()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        using var source = new CancellationTokenSource();

        var created = await world.Create(agent.Id, source.Token);
        await world.Get(agent.Id, created.ConversationId!.Value, source.Token);
        await world.List(agent.Id, token: source.Token);

        Assert.All(world.ObservedTokens, token => Assert.Equal(source.Token, token));
        Assert.NotEmpty(world.ObservedTokens);
    }
}
