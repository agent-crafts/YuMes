using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using YuMes.Agentic.Core;
using YuMes.Application.Conversations.Commands;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Tools;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Tests.Persistence;

/// <summary>Runs persistent conversation turns through the real repositories, unit of work and PostgreSQL.</summary>
public class ConversationTurnIntegrationTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    [PostgresFact]
    public async Task Turns_are_stored_atomically_and_later_turns_receive_the_stored_history()
    {
        var (setup, id) = await StartAsync();
        var runtime = new ScriptedRuntime();
        var replies = new Queue<string>(["first answer", "second answer"]);
        runtime.OnRun = (_, _) => Task.FromResult(replies.Dequeue());

        var first = await RunTurnAsync(setup, id, "first question", runtime);
        var second = await RunTurnAsync(setup, id, "second question", runtime);

        Assert.Equal(ConversationStatus.Succeeded, first.Status);
        Assert.Equal(ConversationStatus.Succeeded, second.Status);
        var history = Assert.Single(runtime.Requests[1].History!);
        Assert.Equal(new AgentConversationTurn("first question", "first answer"), history);
        var messages = await ReadMessagesAsync(id);
        Assert.Equal(
            new[] { "first question", "first answer", "second question", "second answer" },
            messages.Select(m => m.Content));
        Assert.Equal(new[] { 1, 2, 3, 4 }, messages.Select(m => m.Sequence));
        Assert.False(await HasActiveTurnAsync(id));
    }

    [PostgresFact]
    public async Task Turns_on_a_large_conversation_read_a_bounded_history_and_continue_the_sequence()
    {
        var (setup, id) = await StartAsync();
        await SeedTurnsAsync(id, 150);

        var runtime = new ScriptedRuntime { OnRun = (_, _) => Task.FromResult("answer 151") };
        var before = database.Commands.Snapshot().Count;

        var result = await RunTurnAsync(setup, id, "question 151", runtime);
        var turnCommands = database.Commands.Snapshot().Skip(before).ToList();

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        var history = runtime.Requests.Single().History!;
        Assert.Equal(20, history.Count);
        Assert.Equal(new AgentConversationTurn("question 131", "answer 131"), history[0]);
        Assert.Equal(new AgentConversationTurn("question 150", "answer 150"), history[^1]);

        var tail = await ReadMessagesAsync(id);
        Assert.Equal(302, tail.Count);
        Assert.Equal(new[] { 301, 302 }, tail.TakeLast(2).Select(m => m.Sequence));

        // The turn itself never selected stored messages without a database-side limit.
        var messageReads = turnCommands
            .Where(sql => sql.Contains("SELECT", StringComparison.Ordinal)
                && sql.Contains("FROM conversation_messages", StringComparison.Ordinal)
                && !sql.Contains("MAX(", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.NotEmpty(messageReads);
        Assert.All(messageReads, sql => Assert.Contains("LIMIT", sql, StringComparison.Ordinal));
    }

    [PostgresFact]
    public async Task Concurrent_requests_run_the_model_once_and_the_second_is_busy()
    {
        var (setup, id) = await StartAsync();
        var entered = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        var runtime = new ScriptedRuntime
        {
            OnRun = async (_, _) =>
            {
                entered.SetResult();
                await release.Task;
                return "the only answer";
            }
        };

        var firstRun = RunTurnAsync(setup, id, "first request", runtime);
        await entered.Task;
        var second = await RunTurnAsync(setup, id, "second request", runtime);
        release.SetResult();
        var first = await firstRun;

        Assert.Equal(ConversationStatus.Busy, second.Status);
        Assert.Equal(ConversationStatus.Succeeded, first.Status);
        Assert.Single(runtime.Requests);
        var messages = await ReadMessagesAsync(id);
        Assert.Equal(new[] { "first request", "the only answer" }, messages.Select(m => m.Content));
        Assert.False(await HasActiveTurnAsync(id));
    }

    [PostgresFact]
    public async Task Runtime_failure_and_cancellation_store_nothing_and_release_the_claim()
    {
        var (setup, id) = await StartAsync();
        var failing = new ScriptedRuntime
        {
            OnRun = (_, _) => throw new InvalidOperationException("model unavailable")
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => RunTurnAsync(setup, id, "question", failing));

        using var source = new CancellationTokenSource();
        var cancelling = new ScriptedRuntime
        {
            OnRun = async (_, token) =>
            {
                await source.CancelAsync();
                token.ThrowIfCancellationRequested();
                return "never returned";
            }
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => RunTurnAsync(setup, id, "question", cancelling, source.Token));

        Assert.Empty(await ReadMessagesAsync(id));
        Assert.False(await HasActiveTurnAsync(id));

        var retry = await RunTurnAsync(setup, id, "question", new ScriptedRuntime());
        Assert.Equal(ConversationStatus.Succeeded, retry.Status);
        Assert.Equal(2, (await ReadMessagesAsync(id)).Count);
    }

    [PostgresFact]
    public async Task A_conversation_changed_by_another_writer_during_the_run_is_a_conflict_and_nothing_is_stored()
    {
        var (setup, id) = await StartAsync();
        var runtime = new ScriptedRuntime
        {
            OnRun = async (_, _) =>
            {
                // Another writer touches the conversation row without going through the claim.
                await database.ExecuteAsync($"UPDATE conversations SET updated_at_utc = now() WHERE id = '{id}'");
                return "answer";
            }
        };

        var result = await RunTurnAsync(setup, id, "question", runtime);

        Assert.Equal(ConversationStatus.Conflict, result.Status);
        Assert.Single(runtime.Requests);
        Assert.Empty(await ReadMessagesAsync(id));
        Assert.False(await HasActiveTurnAsync(id));
    }

    [PostgresFact]
    public async Task A_claim_lost_during_the_run_prevents_persistence()
    {
        var (setup, id) = await StartAsync();
        var runtime = new ScriptedRuntime
        {
            OnRun = async (_, _) =>
            {
                await database.ExecuteAsync($"UPDATE conversations SET active_turn_id = NULL WHERE id = '{id}'");
                return "answer";
            }
        };

        var result = await RunTurnAsync(setup, id, "question", runtime);

        Assert.Equal(ConversationStatus.Conflict, result.Status);
        Assert.Empty(await ReadMessagesAsync(id));
    }

    [PostgresFact]
    public async Task Expired_claims_can_be_taken_over_while_live_claims_cannot()
    {
        var (setup, id) = await StartAsync();
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var token = CancellationToken.None;

        var first = await repository.TryBeginTurnAsync(setup.MemberId, id, TimeSpan.FromMilliseconds(200), token);
        var whileLive = await repository.TryBeginTurnAsync(setup.MemberId, id, TimeSpan.FromMinutes(1), token);
        await Task.Delay(400);
        var afterExpiry = await repository.TryBeginTurnAsync(setup.MemberId, id, TimeSpan.FromMinutes(1), token);

        Assert.Equal(ConversationTurnClaimStatus.Claimed, first.Status);
        Assert.Equal(ConversationTurnClaimStatus.Busy, whileLive.Status);
        Assert.Equal(ConversationTurnClaimStatus.Claimed, afterExpiry.Status);
        var work = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var stale = await work.ExecuteInTransactionAsync(
            ct => repository.AppendTurnAsync(setup.MemberId, id, first.TurnId, null, "stale", "stale", ct),
            status => status == ConversationAppendStatus.Appended,
            _ => ConversationAppendStatus.Conflict,
            token);
        Assert.Equal(ConversationAppendStatus.Conflict, stale);

        await repository.EndTurnAsync(id, first.TurnId, token);
        Assert.True(await HasActiveTurnAsync(id));
        await repository.EndTurnAsync(id, afterExpiry.TurnId, token);
        Assert.False(await HasActiveTurnAsync(id));
    }

    [PostgresFact]
    public async Task Claims_are_scoped_to_the_owner_and_do_not_reveal_other_conversations()
    {
        var (setup, id) = await StartAsync();
        var other = await ConversationSeeding.AddMemberAsync(database, setup.ProjectId);
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        var foreign = await repository.TryBeginTurnAsync(other, id, TimeSpan.FromMinutes(1), CancellationToken.None);
        var missing = await repository.TryBeginTurnAsync(
            setup.MemberId,
            Guid.NewGuid(),
            TimeSpan.FromMinutes(1),
            CancellationToken.None);

        Assert.Equal(ConversationTurnClaimStatus.NotFound, foreign.Status);
        Assert.Equal(ConversationTurnClaimStatus.NotFound, missing.Status);
        Assert.False(await HasActiveTurnAsync(id));
    }

    [PostgresFact]
    public async Task Turns_run_on_the_pinned_version_after_a_newer_one_is_published()
    {
        var (setup, id) = await StartAsync();
        await ConversationSeeding.PublishNewerVersionAsync(database, setup.ProjectAgentId, "newer-model");
        var runtime = new ScriptedRuntime();

        var result = await RunTurnAsync(setup, id, "question", runtime);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.Equal("model", Assert.Single(runtime.Requests).Agent.Model);
    }

    [PostgresFact]
    public async Task Upgrade_starts_a_new_conversation_on_the_latest_version_and_leaves_the_original_unchanged()
    {
        var (setup, id) = await StartAsync();
        var runtime = new ScriptedRuntime();
        await RunTurnAsync(setup, id, "question", runtime);
        var before = await ReadConversationAsync(id);
        var beforeMessages = await ReadMessagesAsync(id);
        await ConversationSeeding.PublishNewerVersionAsync(database, setup.ProjectAgentId, "newer-model");

        var upgraded = await UpgradeAsync(setup, id);

        Assert.Equal(ConversationStatus.Succeeded, upgraded.Status);
        var after = await ReadConversationAsync(id);
        Assert.Equal(before.ProjectAgentVersionId, after.ProjectAgentVersionId);
        Assert.Equal(before.UpdatedAtUtc, after.UpdatedAtUtc);
        Assert.Equal(beforeMessages.Select(m => m.Content), (await ReadMessagesAsync(id)).Select(m => m.Content));

        var created = await ReadConversationAsync(upgraded.ConversationId!.Value);
        Assert.NotEqual(before.ProjectAgentVersionId, created.ProjectAgentVersionId);
        Assert.Equal(upgraded.ProjectAgentVersionId, created.ProjectAgentVersionId);
        Assert.Equal(setup.MemberId, created.OwnerUserId);
        Assert.Empty(await ReadMessagesAsync(created.Id));

        // The original still runs on its pinned version; the new one runs on the newer version with no history.
        var original = new ScriptedRuntime();
        var fresh = new ScriptedRuntime();
        await RunTurnAsync(setup, id, "again", original);
        await RunTurnAsync(setup, created.Id, "hello", fresh);
        Assert.Equal("model", Assert.Single(original.Requests).Agent.Model);
        Assert.Equal("newer-model", Assert.Single(fresh.Requests).Agent.Model);
        Assert.Empty(fresh.Requests[0].History!);

        // The detail of the original reports the newer version; the upgraded conversation reports none.
        Assert.Equal(2, (await GetAsync(setup, id)).NewerVersion!.Number);
        Assert.Null((await GetAsync(setup, created.Id)).NewerVersion);
        Assert.Equal(ConversationStatus.UpToDate, (await UpgradeAsync(setup, created.Id)).Status);
    }

    [PostgresFact]
    public async Task Upgrade_is_not_available_across_owners_or_without_a_newer_version()
    {
        var (setup, id) = await StartAsync();
        var other = await ConversationSeeding.AddMemberAsync(database, setup.ProjectId);

        var upToDate = await UpgradeAsync(setup, id);
        await ConversationSeeding.PublishNewerVersionAsync(database, setup.ProjectAgentId, "newer-model");
        var foreign = await UpgradeAsync(setup with { MemberId = other }, id);

        Assert.Equal(ConversationStatus.UpToDate, upToDate.Status);
        Assert.Equal(ConversationStatus.NotFound, foreign.Status);
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        Assert.Equal(1, await context.Conversations.CountAsync(c => c.OwnerUserId == setup.MemberId));
    }

    [PostgresFact]
    public async Task Revoked_membership_during_the_run_prevents_persistence()
    {
        var (setup, id) = await StartAsync();
        var runtime = new ScriptedRuntime
        {
            OnRun = async (_, _) =>
            {
                await database.ExecuteAsync(
                    $"DELETE FROM project_members WHERE project_id = '{setup.ProjectId}' "
                    + $"AND user_id = '{setup.MemberId}'");
                return "answer";
            }
        };

        var result = await RunTurnAsync(setup, id, "question", runtime);

        Assert.Equal(ConversationStatus.NotFound, result.Status);
        Assert.Empty(await ReadMessagesAsync(id));
        Assert.False(await HasActiveTurnAsync(id));
    }

    private async Task<(ConversationSeed Setup, Guid Id)> StartAsync()
    {
        var setup = await ConversationSeeding.SeedAsync(database);
        await using var scope = database.Services.CreateAsyncScope();
        var created = await new CreateConversationHandler(
            scope.ServiceProvider.GetRequiredService<IConversationRepository>(),
            scope.ServiceProvider.GetRequiredService<IProjectAgentRepository>(),
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
            new TestApplicationContext(setup.MemberId, setup.ProjectId),
            new YuMes.Application.Projects.Helpers.ProjectManagementAccess(
                new TestApplicationContext(setup.MemberId, setup.ProjectId),
                scope.ServiceProvider.GetRequiredService<IProjectRepository>(),
                scope.ServiceProvider.GetRequiredService<IUserRepository>()))
            .Handle(new CreateConversationCommand(setup.AgentId, setup.ProjectId), CancellationToken.None);

        return (setup, created.ConversationId!.Value);
    }

    private async Task<RunConversationTurnResult> RunTurnAsync(
        ConversationSeed setup,
        Guid conversationId,
        string prompt,
        ScriptedRuntime runtime,
        CancellationToken token = default)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var handler = new RunConversationTurnHandler(
            services.GetRequiredService<IConversationRepository>(),
            services.GetRequiredService<IProjectAgentRepository>(),
            services.GetRequiredService<IAgentRepository>(),
            services.GetRequiredService<IUserRepository>(),
            services.GetRequiredService<IProjectRepository>(),
            new AuthorizedToolProvider(
                services.GetRequiredService<IToolRepository>(),
                [],
                NullLogger<AuthorizedToolProvider>.Instance),
            runtime,
            services.GetRequiredService<IUnitOfWork>(),
            new TestApplicationContext(setup.MemberId, setup.ProjectId),
            new YuMes.Application.Projects.Helpers.ProjectManagementAccess(
                new TestApplicationContext(setup.MemberId, setup.ProjectId),
                services.GetRequiredService<IProjectRepository>(),
                services.GetRequiredService<IUserRepository>()));

        return await handler.Handle(
            new RunConversationTurnCommand(setup.AgentId, conversationId, prompt, setup.ProjectId),
            token);
    }

    private async Task<UpgradeConversationResult> UpgradeAsync(ConversationSeed setup, Guid conversationId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;

        return await new UpgradeConversationHandler(
            services.GetRequiredService<IConversationRepository>(),
            services.GetRequiredService<IProjectAgentRepository>(),
            services.GetRequiredService<IUnitOfWork>(),
            new TestApplicationContext(setup.MemberId, setup.ProjectId),
            new YuMes.Application.Projects.Helpers.ProjectManagementAccess(
                new TestApplicationContext(setup.MemberId, setup.ProjectId),
                services.GetRequiredService<IProjectRepository>(),
                services.GetRequiredService<IUserRepository>()))
            .Handle(
                new UpgradeConversationCommand(setup.AgentId, conversationId, setup.ProjectId),
                CancellationToken.None);
    }

    private async Task<YuMes.Application.Conversations.Models.ConversationDetail> GetAsync(
        ConversationSeed setup,
        Guid conversationId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var result = await new YuMes.Application.Conversations.Queries.GetConversationHandler(
            services.GetRequiredService<IConversationRepository>(),
            services.GetRequiredService<IProjectAgentRepository>(),
            new TestApplicationContext(setup.MemberId, setup.ProjectId))
            .Handle(new YuMes.Application.Conversations.Queries.GetConversationQuery(setup.AgentId, conversationId), CancellationToken.None);

        return result.Conversation!;
    }

    private async Task SeedTurnsAsync(Guid conversationId, int turns)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();

        for (var turn = 1; turn <= turns; turn++)
        {
            context.ConversationMessages.Add(ConversationMessage.Create(
                conversationId,
                turn * 2 - 1,
                ConversationMessageRole.User,
                $"question {turn}"));
            context.ConversationMessages.Add(ConversationMessage.Create(
                conversationId,
                turn * 2,
                ConversationMessageRole.Assistant,
                $"answer {turn}"));
        }

        await context.SaveChangesAsync();
    }

    private async Task<Conversation> ReadConversationAsync(Guid conversationId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        return await context.Conversations.AsNoTracking().SingleAsync(c => c.Id == conversationId);
    }

    private async Task<IReadOnlyList<ConversationMessage>> ReadMessagesAsync(Guid conversationId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        return await context.ConversationMessages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.Sequence)
            .ToListAsync();
    }

    private async Task<bool> HasActiveTurnAsync(Guid conversationId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        return await context.Conversations
            .AsNoTracking()
            .AnyAsync(c => c.Id == conversationId && EF.Property<Guid?>(c, "ActiveTurnId") != null);
    }

    private sealed class ScriptedRuntime : IAgentRunner
    {
        public List<AgentRunRequest> Requests { get; } = [];
        public Func<AgentRunRequest, CancellationToken, Task<string>> OnRun { get; set; } =
            (_, _) => Task.FromResult("assistant reply");

        public async Task<AgentRunResponse> RunAsync(
            AgentRunRequest request,
            CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return new AgentRunResponse(await OnRun(request, cancellationToken));
        }

        public Task<AgentRunResponse<T>> RunAsync<T>(
            AgentRunRequest request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
