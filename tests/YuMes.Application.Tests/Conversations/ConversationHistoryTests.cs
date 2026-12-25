using YuMes.Agentic.Core;
using YuMes.Application.Agents.Playground;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tests.Conversations;

public class ConversationHistoryTests
{
    [Fact]
    public async Task Empty_conversation_has_empty_history()
    {
        var (world, agent, id) = await StartAsync();

        var result = await world.History(agent.Id, id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.Empty(result.History);
        Assert.Equal(world.ActiveVersion(agent).Id, result.ProjectAgentVersionId);
    }

    [Fact]
    public async Task History_maps_roles_in_chronological_order()
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();
        AddTurn(world, conversation, "first question", "first answer");
        AddTurn(world, conversation, "second question", "second answer");

        var result = await world.History(agent.Id, id);

        Assert.Equal(
            new[]
            {
                new AgentConversationTurn("first question", "first answer"),
                new AgentConversationTurn("second question", "second answer"),
            },
            result.History);
    }

    [Fact]
    public async Task Incomplete_turns_are_not_sent_to_the_runtime()
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();
        AddTurn(world, conversation, "answered", "reply");
        world.Seed(conversation.Id, ConversationMessageRole.User, "reply never arrived");
        AddTurn(world, conversation, "retried", "second reply");
        world.Seed(conversation.Id, ConversationMessageRole.User, "pending question");

        var result = await world.History(agent.Id, id);

        Assert.Equal(
            new[]
            {
                new AgentConversationTurn("answered", "reply"),
                new AgentConversationTurn("retried", "second reply"),
            },
            result.History);
    }

    [Theory]
    [InlineData(19, 19)]
    [InlineData(20, 20)]
    [InlineData(21, 20)]
    [InlineData(45, 20)]
    public async Task History_is_limited_to_the_most_recent_turns_and_stored_messages_are_kept(
        int storedTurns,
        int expectedTurns)
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();

        for (var turn = 1; turn <= storedTurns; turn++)
        {
            AddTurn(world, conversation, $"question {turn}", $"answer {turn}");
        }

        var result = await world.History(agent.Id, id);

        Assert.Equal(expectedTurns, result.History.Count);
        Assert.Equal($"question {storedTurns}", result.History[^1].User);
        Assert.Equal($"question {storedTurns - expectedTurns + 1}", result.History[0].User);
        Assert.Equal(storedTurns * 2, world.HistoryOf(world.Stored.Single().Id).Count);
        Assert.Equal(storedTurns * 2, (await world.Get(agent.Id, id)).Conversation!.Messages.Count);
    }

    [Fact]
    public async Task History_is_read_through_a_bounded_window_never_the_whole_conversation()
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();

        for (var turn = 1; turn <= 60; turn++)
        {
            AddTurn(world, conversation, $"question {turn}", $"answer {turn}");
        }

        var history = await world.History(agent.Id, id);
        await world.Get(agent.Id, id);

        Assert.Equal(20, history.History.Count);
        Assert.Equal(
            // 201 is the display window plus one row that detects older messages.
            new[] { PlaygroundHistoryLimits.MaxTurns * 2 + 2, 201 },
            world.RecentReads);
    }

    [Fact]
    public async Task A_window_that_starts_on_a_reply_still_yields_the_full_set_of_complete_turns()
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();

        for (var turn = 1; turn <= 21; turn++)
        {
            AddTurn(world, conversation, $"question {turn}", $"answer {turn}");
        }

        // A dangling question (its reply never arrived) shifts the window so it starts on a reply, which is skipped.
        world.Seed(conversation.Id, ConversationMessageRole.User, "dangling question");
        var result = await world.History(agent.Id, id);

        Assert.Equal(20, result.History.Count);
        Assert.Equal("question 2", result.History[0].User);
        Assert.Equal("answer 21", result.History[^1].Assistant);
    }

    [Fact]
    public async Task Total_length_boundary_keeps_the_most_recent_turns_that_fit()
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();
        var halfLimit = (int)(PlaygroundHistoryLimits.MaxTotalLength / 2);

        // Each turn is exactly half the limit, so two fit and a third does not.
        for (var turn = 1; turn <= 3; turn++)
        {
            AddTurn(world, conversation, $"{turn}", new string('a', halfLimit - 1));
        }

        var result = await world.History(agent.Id, id);

        Assert.Equal(new[] { "2", "3" }, result.History.Select(t => t.User));
        var total = result.History.Sum(t => (long)t.User.Length + t.Assistant.Length);
        Assert.Equal(PlaygroundHistoryLimits.MaxTotalLength, total);
        Assert.Equal(6, world.HistoryOf(world.Stored.Single().Id).Count);
    }

    [Fact]
    public async Task One_character_over_the_total_limit_drops_the_older_turn_instead_of_skipping_ahead()
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();
        var halfLimit = (int)(PlaygroundHistoryLimits.MaxTotalLength / 2);
        AddTurn(world, conversation, "small old turn", "x");
        AddTurn(world, conversation, "1", new string('a', halfLimit));
        AddTurn(world, conversation, "2", new string('b', halfLimit));

        var result = await world.History(agent.Id, id);

        // Newest turn is 64001 characters; adding the second pushes the total over, so selection stops there.
        Assert.Equal(new[] { "2" }, result.History.Select(t => t.User));
    }

    [Fact]
    public async Task Selection_stays_contiguous_and_never_reaches_past_a_turn_that_does_not_fit()
    {
        var (world, agent, id) = await StartAsync();
        var conversation = world.Stored.Single();
        var user = new string('u', PlaygroundHistoryLimits.MaxUserLength);
        var assistant = new string('a', PlaygroundHistoryLimits.MaxAssistantLength);
        AddTurn(world, conversation, "tiny older turn", "x");
        AddTurn(world, conversation, user, assistant);
        AddTurn(world, conversation, user, assistant);

        var result = await world.History(agent.Id, id);

        // The two large turns total 152,000 characters, so only the newest fits; the tiny turn must not be pulled in.
        var turn = Assert.Single(result.History);
        Assert.Equal(user, turn.User);
        Assert.Equal(6, world.HistoryOf(world.Stored.Single().Id).Count);
    }

    [Fact]
    public async Task A_turn_at_the_per_message_maximums_is_included()
    {
        var (world, agent, id) = await StartAsync();
        AddTurn(world, 
            world.Stored.Single(),
            new string('u', PlaygroundHistoryLimits.MaxUserLength),
            new string('a', PlaygroundHistoryLimits.MaxAssistantLength));

        var result = await world.History(agent.Id, id);

        var turn = Assert.Single(result.History);
        Assert.Equal(PlaygroundHistoryLimits.MaxUserLength, turn.User.Length);
        Assert.Equal(PlaygroundHistoryLimits.MaxAssistantLength, turn.Assistant.Length);
    }

    [Fact]
    public void Playground_limits_match_the_stored_message_limits()
    {
        Assert.Equal(PlaygroundHistoryLimits.MaxUserLength, ConversationMessage.UserContentLimit);
        Assert.Equal(PlaygroundHistoryLimits.MaxAssistantLength, ConversationMessage.AssistantContentLimit);
    }

    [Fact]
    public async Task History_keeps_the_stored_version_after_a_newer_publication()
    {
        var (world, agent, id) = await StartAsync();
        var original = world.ActiveVersion(agent);
        var assignment = world.Assignment(agent);
        assignment.Activate(assignment.AddDraft("Newer instructions", "model", 0.3m));

        var result = await world.History(agent.Id, id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.Equal(original.Id, result.ProjectAgentVersionId);
    }

    [Fact]
    public async Task Unauthorized_callers_receive_no_history()
    {
        var (world, agent, id) = await StartAsync();
        AddTurn(world, world.Stored.Single(), "private question", "private answer");
        var other = world.AddMember();
        var outsider = world.AddUser();

        world.SignIn(other);
        var foreign = await world.History(agent.Id, id);
        world.SignIn(outsider);
        var notMember = await world.History(agent.Id, id);
        var missing = await world.History(agent.Id, Guid.NewGuid());
        var otherAgent = await world.History(world.AddAgent().Id, id);

        Assert.All(
            new[] { foreign, notMember, missing, otherAgent },
            result =>
            {
                Assert.Equal(ConversationStatus.NotFound, result.Status);
                Assert.Null(result.ProjectAgentVersionId);
                Assert.Empty(result.History);
            });
    }

    [Fact]
    public async Task Revoked_membership_denies_history()
    {
        var (world, agent, id) = await StartAsync();
        AddTurn(world, world.Stored.Single(), "question", "answer");
        world.RemoveMember(world.Caller!);

        var result = await world.History(agent.Id, id);

        Assert.Equal(ConversationStatus.NotFound, result.Status);
        Assert.Empty(result.History);
    }

    [Fact]
    public void History_query_accepts_identifiers_only_so_callers_cannot_supply_history()
    {
        var parameters = typeof(GetConversationHistoryQuery).GetProperties()
            .Where(p => p.DeclaringType == typeof(GetConversationHistoryQuery) && p.Name != "EqualityContract")
            .ToDictionary(p => p.Name, p => p.PropertyType);

        Assert.Equal(
            new Dictionary<string, Type>
            {
                [nameof(GetConversationHistoryQuery.AgentId)] = typeof(Guid),
                [nameof(GetConversationHistoryQuery.ConversationId)] = typeof(Guid),
                [nameof(GetConversationHistoryQuery.ProjectId)] = typeof(Guid?),
            },
            parameters);
    }

    private static async Task<(ConversationWorld World, Agent Agent, Guid Id)> StartAsync()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        var created = await world.Create(agent.Id);

        return (world, agent, created.ConversationId!.Value);
    }

    private static void AddTurn(ConversationWorld world, Conversation conversation, string user, string assistant) =>
        world.SeedTurn(conversation.Id, user, assistant);
}
