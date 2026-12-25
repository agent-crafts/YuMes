using YuMes.Agentic.Core;
using YuMes.Application.Agents.Playground;
using YuMes.Application.Conversations.Commands;
using YuMes.Application.Conversations.Enums;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tests.Conversations;

public class RunConversationTurnTests
{
    [Fact]
    public async Task Successful_turn_stores_the_user_and_assistant_messages_together_and_releases_the_claim()
    {
        var (world, agent, id) = await StartAsync();
        world.Runtime.OnRun = (_, _) => Task.FromResult("  the answer  ");

        var result = await world.RunTurn(agent.Id, id, "  the question  ");

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.Equal("the answer", result.Output);
        Assert.Equal(world.ActiveVersion(agent).Id, result.ProjectAgentVersionId);
        var messages = world.HistoryOf(world.Stored.Single().Id);
        Assert.Equal(new[] { 1, 2 }, messages.Select(m => m.Sequence));
        Assert.Equal(
            new[] { ConversationMessageRole.User, ConversationMessageRole.Assistant },
            messages.Select(m => m.Role));
        Assert.Equal(new[] { "the question", "the answer" }, messages.Select(m => m.Content));
        var request = Assert.Single(world.Runtime.Requests);
        Assert.Equal("the question", request.Input);
        Assert.Empty(request.History!);
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public async Task Later_turns_receive_the_persisted_history_in_order()
    {
        var (world, agent, id) = await StartAsync();
        var replies = new Queue<string>(["first answer", "second answer", "third answer"]);
        world.Runtime.OnRun = (_, _) => Task.FromResult(replies.Dequeue());

        await world.RunTurn(agent.Id, id, "first question");
        await world.RunTurn(agent.Id, id, "second question");
        var third = await world.RunTurn(agent.Id, id, "third question");

        Assert.Equal(ConversationStatus.Succeeded, third.Status);
        Assert.Equal(
            new[]
            {
                new AgentConversationTurn("first question", "first answer"),
                new AgentConversationTurn("second question", "second answer"),
            },
            world.Runtime.Requests[2].History);
        Assert.Equal(6, world.HistoryOf(world.Stored.Single().Id).Count);
    }

    [Fact]
    public void Turn_command_has_no_history_member_so_clients_cannot_supply_history()
    {
        var members = typeof(RunConversationTurnCommand).GetProperties()
            .Where(p => p.DeclaringType == typeof(RunConversationTurnCommand) && p.Name != "EqualityContract")
            .Select(p => p.Name)
            .Order();

        Assert.Equal(
            new[]
            {
                nameof(RunConversationTurnCommand.AgentId),
                nameof(RunConversationTurnCommand.ConversationId),
                nameof(RunConversationTurnCommand.ExpectedProjectId),
                nameof(RunConversationTurnCommand.ExplicitScope),
                nameof(RunConversationTurnCommand.Prompt),
            }.Order(),
            members);
    }

    [Fact]
    public async Task Turn_runs_on_the_pinned_version_after_a_newer_one_is_published()
    {
        var (world, agent, id) = await StartAsync();
        var pinned = world.ActiveVersion(agent);
        var assignment = world.Assignment(agent);
        assignment.Activate(assignment.AddDraft("Newer instructions", "newer-model", 0.9m));

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.Equal(pinned.Id, result.ProjectAgentVersionId);
        var definition = Assert.Single(world.Runtime.Requests).Agent;
        Assert.Equal(pinned.Model, definition.Model);
        Assert.Contains(pinned.Instructions, definition.Instructions);
        Assert.DoesNotContain("Newer instructions", definition.Instructions);
    }

    [Fact]
    public async Task Unauthorized_callers_cannot_run_a_turn_and_the_runtime_is_never_invoked()
    {
        var (world, agent, id) = await StartAsync();
        var other = world.AddMember();
        var outsider = world.AddUser();
        var otherAgent = world.AddAgent();

        world.SignIn(other);
        var foreign = await world.RunTurn(agent.Id, id, "question");
        world.SignIn(outsider);
        var notMember = await world.RunTurn(agent.Id, id, "question");
        var missing = await world.RunTurn(agent.Id, Guid.NewGuid(), "question");
        world.SignIn(world.Caller!);
        world.SignIn(world.AddMember());
        var wrongAgent = await world.RunTurn(otherAgent.Id, id, "question");

        Assert.All(
            new[] { foreign, notMember, missing, wrongAgent },
            result => Assert.Equal(ConversationStatus.NotFound, result.Status));
        Assert.Empty(world.Runtime.Requests);
        Assert.Empty(world.HistoryOf(world.Stored.Single().Id));
        Assert.Empty(world.ActiveTurns);
    }

    [Theory]
    [InlineData("membership")]
    [InlineData("agent")]
    public async Task Revoked_access_denies_a_turn(string revoked)
    {
        var (world, agent, id) = await StartAsync();

        if (revoked == "membership")
        {
            world.RemoveMember(world.Caller!);
        }
        else
        {
            world.Assignment(agent).Disable();
        }

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.NotFound, result.Status);
        Assert.Empty(world.Runtime.Requests);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bad\0text")]
    public async Task Invalid_prompts_are_rejected_before_execution(string? prompt)
    {
        var (world, agent, id) = await StartAsync();

        var result = await world.RunTurn(agent.Id, id, prompt);

        Assert.Equal(ConversationStatus.InvalidInput, result.Status);
        Assert.Empty(world.Runtime.Requests);
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public async Task Prompt_length_boundary_follows_the_user_message_limit()
    {
        var (world, agent, id) = await StartAsync();

        var tooLong = await world.RunTurn(agent.Id, id, new string('q', ConversationMessage.UserContentLimit + 1));
        var atLimit = await world.RunTurn(agent.Id, id, new string('q', ConversationMessage.UserContentLimit));

        Assert.Equal(ConversationStatus.InvalidInput, tooLong.Status);
        Assert.Equal(ConversationStatus.Succeeded, atLimit.Status);
        Assert.Single(world.Runtime.Requests);
    }

    [Fact]
    public async Task Runtime_failure_stores_nothing_and_releases_the_claim_so_the_turn_can_be_retried()
    {
        var (world, agent, id) = await StartAsync();
        world.Runtime.OnRun = (_, _) => throw new InvalidOperationException("model unavailable");

        await Assert.ThrowsAsync<InvalidOperationException>(() => world.RunTurn(agent.Id, id, "question"));

        Assert.Empty(world.HistoryOf(world.Stored.Single().Id));
        Assert.Empty(world.ActiveTurns);

        world.Runtime.OnRun = (_, _) => Task.FromResult("recovered");
        var retry = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.Succeeded, retry.Status);
        Assert.Equal(new[] { 1, 2 }, world.HistoryOf(world.Stored.Single().Id).Select(m => m.Sequence));
    }

    [Fact]
    public async Task Cancellation_stores_nothing_and_releases_the_claim()
    {
        var (world, agent, id) = await StartAsync();
        var commitsBefore = world.Commits;
        using var source = new CancellationTokenSource();
        world.Runtime.OnRun = async (_, token) =>
        {
            await source.CancelAsync();
            token.ThrowIfCancellationRequested();
            return "never returned";
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => world.RunTurn(agent.Id, id, "question", source.Token));

        Assert.Empty(world.HistoryOf(world.Stored.Single().Id));
        Assert.Empty(world.ActiveTurns);
        Assert.Equal(commitsBefore, world.Commits);
    }

    [Fact]
    public async Task Cancellation_token_reaches_the_runtime()
    {
        var (world, agent, id) = await StartAsync();
        using var source = new CancellationTokenSource();
        CancellationToken observed = default;
        world.Runtime.OnRun = (_, token) =>
        {
            observed = token;
            return Task.FromResult("reply");
        };

        await world.RunTurn(agent.Id, id, "question", source.Token);

        Assert.Equal(source.Token, observed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Blank_responses_are_never_persisted(string output)
    {
        var (world, agent, id) = await StartAsync();
        world.Runtime.OnRun = (_, _) => Task.FromResult(output);

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.InvalidResponse, result.Status);
        Assert.Empty(world.HistoryOf(world.Stored.Single().Id));
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public async Task Response_length_boundary_follows_the_assistant_message_limit()
    {
        var (world, agent, id) = await StartAsync();
        world.Runtime.OnRun = (_, _) => Task.FromResult(new string('a', ConversationMessage.AssistantContentLimit + 1));

        var tooLong = await world.RunTurn(agent.Id, id, "first");
        world.Runtime.OnRun = (_, _) => Task.FromResult(new string('a', ConversationMessage.AssistantContentLimit));
        var atLimit = await world.RunTurn(agent.Id, id, "second");

        Assert.Equal(ConversationStatus.InvalidResponse, tooLong.Status);
        Assert.Equal(ConversationStatus.Succeeded, atLimit.Status);
        Assert.Equal(2, world.HistoryOf(world.Stored.Single().Id).Count);
    }

    [Fact]
    public async Task Concurrent_request_is_rejected_as_busy_without_running_the_model_twice()
    {
        var (world, agent, id) = await StartAsync();
        RunConversationTurnResult? concurrent = null;
        world.Runtime.OnRun = async (_, _) =>
        {
            concurrent = await world.RunTurn(agent.Id, id, "second request");
            return "first answer";
        };

        var first = await world.RunTurn(agent.Id, id, "first request");

        Assert.Equal(ConversationStatus.Succeeded, first.Status);
        Assert.Equal(ConversationStatus.Busy, concurrent!.Status);
        Assert.Single(world.Runtime.Requests);
        Assert.Equal(new[] { "first request", "first answer" }, world.HistoryOf(world.Stored.Single().Id).Select(m => m.Content));
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public async Task Persistence_conflict_is_reported_without_rerunning_the_model()
    {
        var (world, agent, id) = await StartAsync();
        world.FailNextSave = true;

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.Conflict, result.Status);
        Assert.Null(result.Output);
        Assert.Single(world.Runtime.Requests);

        // The in-memory double cannot roll back; the database rollback is covered by the PostgreSQL tests.
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public async Task A_lost_claim_prevents_persistence()
    {
        var (world, agent, id) = await StartAsync();
        world.LoseClaimBeforePersist = true;

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.Conflict, result.Status);
        Assert.Single(world.Runtime.Requests);
        Assert.Empty(world.HistoryOf(world.Stored.Single().Id));
    }

    [Fact]
    public async Task Access_revoked_while_the_model_runs_prevents_persistence()
    {
        var (world, agent, id) = await StartAsync();
        var caller = world.Caller!;
        world.Runtime.OnRun = (_, _) =>
        {
            world.RemoveMember(caller);
            return Task.FromResult("answer for a revoked user");
        };

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.NotFound, result.Status);
        Assert.Null(result.Output);
        Assert.Empty(world.HistoryOf(world.Stored.Single().Id));
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public async Task Project_deactivated_during_execution_prevents_persistence()
    {
        var (world, agent, id) = await StartAsync();
        world.Runtime.OnRun = (_, _) =>
        {
            world.DeactivateProject();
            return Task.FromResult("answer for an inactive project");
        };

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.NotFound, result.Status);
        Assert.Null(result.Output);
        Assert.Empty(world.HistoryOf(id));
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public async Task Member_turns_receive_the_authorized_execution_context()
    {
        var (world, agent, id) = await StartAsync();

        var result = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        var context = Assert.IsType<YuMes.Agentic.Context.AgentContext>(world.Runtime.Requests.Single().Context);
        Assert.Contains(context.Items, item => item.Name == "project.name");
    }

    [Fact]
    public async Task A_conversation_of_another_agent_is_not_found_even_while_its_claim_is_held()
    {
        var (world, agent, id) = await StartAsync();
        var otherAgent = world.AddAgent();
        var heldClaim = Guid.NewGuid();
        world.ActiveTurns[id] = heldClaim;

        var wrongAgent = await world.RunTurn(otherAgent.Id, id, "question");

        Assert.Equal(ConversationStatus.NotFound, wrongAgent.Status);
        Assert.Equal(heldClaim, world.ActiveTurns[id]);
        Assert.Empty(world.Runtime.Requests);

        // The legitimate association is still reported as busy while the claim is live.
        var sameAgent = await world.RunTurn(agent.Id, id, "question");
        Assert.Equal(ConversationStatus.Busy, sameAgent.Status);
    }

    [Fact]
    public async Task Another_users_conversation_is_not_found_rather_than_busy_while_claimed()
    {
        var (world, agent, id) = await StartAsync();
        world.ActiveTurns[id] = Guid.NewGuid();
        world.SignIn(world.AddMember());

        var foreign = await world.RunTurn(agent.Id, id, "question");

        Assert.Equal(ConversationStatus.NotFound, foreign.Status);
        Assert.Empty(world.Runtime.Requests);
    }

    [Fact]
    public void The_claim_lease_comfortably_outlives_the_execution_deadline()
    {
        Assert.Equal(TimeSpan.FromSeconds(90), RunConversationTurnHandler.ExecutionDeadline);
        Assert.True(RunConversationTurnHandler.TurnLease >= RunConversationTurnHandler.ExecutionDeadline * 2);
    }

    [Fact]
    public async Task Exceeding_the_execution_deadline_stores_nothing_and_releases_the_claim()
    {
        var (world, agent, id) = await StartAsync();
        world.Runtime.OnRun = async (_, token) =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return "never";
        };
        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => world.RunTurn(agent.Id, id, "slow question", deadline.Token));

        Assert.Empty(world.HistoryOf(world.Stored.Single().Id));
        Assert.Empty(world.ActiveTurns);
    }

    [Fact]
    public void Playground_history_limits_are_unchanged()
    {
        Assert.Equal(20, PlaygroundHistoryLimits.MaxTurns);
        Assert.Equal(12000, PlaygroundHistoryLimits.MaxUserLength);
        Assert.Equal(64000, PlaygroundHistoryLimits.MaxAssistantLength);
        Assert.Equal(128000, PlaygroundHistoryLimits.MaxTotalLength);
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
}
