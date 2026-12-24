using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Tests.Persistence;

public class ConversationRepositoryTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(3);

    [PostgresFact]
    public async Task Recent_messages_come_back_in_sequence_order()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version);

        // Row ids and insert order both run opposite to sequence order. PostgreSQL may still satisfy the query from
        // the (conversation_id, sequence) index, so this documents the contract rather than proving the ORDER BY;
        // the explicit ordering in the repository is what guarantees it at any size.
        var user = ConversationMessageRole.User;
        var assistant = ConversationMessageRole.Assistant;
        await InsertMessageAsync(id, 3, user, "third", "00000000-0000-0000-0000-000000000001");
        await InsertMessageAsync(id, 2, assistant, "second", "80000000-0000-0000-0000-000000000001");
        await InsertMessageAsync(id, 1, user, "first", "ff000000-0000-0000-0000-000000000001");

        var conversation = await ReadAsync(owner, id);
        var messages = await ReadMessagesAsync(owner, id, 10);

        Assert.Equal(owner, conversation.OwnerUserId);
        Assert.Equal(version.Id, conversation.ProjectAgentVersionId);
        Assert.Equal(new[] { 1, 2, 3 }, messages.Select(m => m.Sequence));
        Assert.Equal(new[] { "first", "second", "third" }, messages.Select(m => m.Content));
        Assert.Equal(
            new[] { ConversationMessageRole.User, ConversationMessageRole.Assistant, ConversationMessageRole.User },
            messages.Select(m => m.Role));
        Assert.All(messages, m => Assert.Equal(id, m.ConversationId));
    }

    [PostgresFact]
    public async Task Append_stores_both_messages_with_contiguous_sequences_without_loading_history()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");
        var claim = await ClaimTurnAsync(owner, id);
        var before = database.Commands.Snapshot().Count;

        var status = await AppendAsync(owner, id, claim, "three", "four");

        Assert.Equal(ConversationAppendStatus.Appended, status);
        var statements = database.Commands.Snapshot().Skip(before).ToList();

        // The only read of the messages table is the newest-sequence aggregate; no message content is selected.
        var reads = statements.Where(sql => sql.Contains("SELECT", StringComparison.Ordinal)
            && sql.Contains("conversation_messages", StringComparison.Ordinal)).ToList();
        var newestSequence = Assert.Single(reads);
        Assert.Contains("MAX(", newestSequence, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("content", newestSequence, StringComparison.OrdinalIgnoreCase);

        var messages = await ReadMessagesAsync(owner, id);
        Assert.Equal(new[] { 1, 2, 3, 4 }, messages.Select(m => m.Sequence));
        Assert.Equal(new[] { "one", "two", "three", "four" }, messages.Select(m => m.Content));
        Assert.Equal(
            new[] { ConversationMessageRole.User, ConversationMessageRole.Assistant, ConversationMessageRole.User, ConversationMessageRole.Assistant },
            messages.Select(m => m.Role));
        Assert.NotNull((await ReadAsync(owner, id)).UpdatedAtUtc);
    }

    [PostgresFact]
    public async Task Concurrent_appends_to_one_conversation_keep_sequences_contiguous_and_unique()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");
        var claim = await ClaimTurnAsync(owner, id);

        // Both writers hold the same live claim and the same history token. The row lock taken by the first append
        // makes the second wait; it then fails the token check, so only one turn is stored, with contiguous sequences.
        var results = await Task.WhenAll(
            AppendAsync(owner, id, claim, "left question", "left answer"),
            AppendAsync(owner, id, claim, "right question", "right answer"));

        Assert.Single(results, ConversationAppendStatus.Appended);
        Assert.Single(results, ConversationAppendStatus.Conflict);
        var messages = await ReadMessagesAsync(owner, id);
        Assert.Equal(4, messages.Count);
        Assert.Equal(new[] { 1, 2, 3, 4 }, messages.Select(m => m.Sequence));
    }

    [PostgresFact]
    public async Task Append_conflicts_when_the_history_changed_after_the_turn_read_it()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");
        var claim = await ClaimTurnAsync(owner, id);
        var readToken = (await ReadAsync(owner, id)).UpdatedAtUtc;

        // Another turn commits history after this one read the conversation.
        Assert.Equal(ConversationAppendStatus.Appended, await AppendAsync(owner, id, claim, "first", "answer", null));

        Assert.Equal(
            ConversationAppendStatus.Conflict,
            await AppendAsync(owner, id, claim, "second", "answer", readToken));
        Assert.Equal(4, (await ReadMessagesAsync(owner, id)).Count);
    }

    [PostgresFact]
    public async Task Append_is_rejected_for_an_expired_claim_and_stores_nothing()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");
        var claim = await ClaimTurnAsync(owner, id, TimeSpan.FromMilliseconds(50));
        await Task.Delay(150);

        var status = await AppendAsync(owner, id, claim, "late question", "late answer");

        Assert.Equal(ConversationAppendStatus.Conflict, status);
        Assert.Equal(2, (await ReadMessagesAsync(owner, id)).Count);
        Assert.Null((await ReadAsync(owner, id)).UpdatedAtUtc);
    }

    [PostgresFact]
    public async Task Append_is_rejected_after_another_turn_takes_over_the_claim()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version);
        var stale = await ClaimTurnAsync(owner, id, TimeSpan.FromMilliseconds(50));
        await Task.Delay(150);
        var current = await ClaimTurnAsync(owner, id);

        Assert.Equal(ConversationAppendStatus.Conflict, await AppendAsync(owner, id, stale, "stale", "stale"));
        Assert.Equal(ConversationAppendStatus.Appended, await AppendAsync(owner, id, current, "current", "answer"));

        Assert.Equal(new[] { "current", "answer" }, (await ReadMessagesAsync(owner, id)).Select(m => m.Content));
    }

    [PostgresFact]
    public async Task Append_rolls_back_with_its_unit_of_work_when_a_later_step_fails()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");
        var claim = await ClaimTurnAsync(owner, id);

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
            var work = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            await Assert.ThrowsAsync<InvalidOperationException>(() => work.ExecuteInTransactionAsync(
                async token =>
                {
                    await repository.AppendTurnAsync(owner, id, claim, null, "three", "four", token);
                    await work.SaveChangesAsync(token);
                    throw new InvalidOperationException("Later step failed.");
                },
                _ => true,
                _ => ConversationAppendStatus.Conflict));
        }

        Assert.Equal(2, (await ReadMessagesAsync(owner, id)).Count);
        Assert.Null((await ReadAsync(owner, id)).UpdatedAtUtc);
    }

    [PostgresFact]
    public async Task Recent_retrieval_is_bounded_by_the_database_for_large_conversations()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(
            owner,
            version,
            Enumerable.Range(1, 300).Select(n => $"message {n}").ToArray());

        var before = database.Commands.Snapshot().Count;
        var recent = await ReadMessagesAsync(owner, id, 10);

        Assert.Equal(Enumerable.Range(291, 10), recent.Select(m => m.Sequence));
        Assert.Equal("message 300", recent[^1].Content);

        var select = Assert.Single(
            database.Commands.Snapshot().Skip(before),
            sql => sql.Contains("FROM conversation_messages", StringComparison.Ordinal)
                && sql.Contains("LIMIT", StringComparison.Ordinal));
        Assert.Contains("ORDER BY", select, StringComparison.Ordinal);
        Assert.Contains("DESC", select, StringComparison.Ordinal);
    }

    [PostgresFact]
    public async Task Recent_retrieval_rejects_invalid_limits_and_unknown_conversations()
    {
        var owner = await CreateUserAsync();
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.GetMessagesAsync(owner, Guid.NewGuid(), null, 0, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.GetMessagesAsync(owner, Guid.NewGuid(), null, 501, CancellationToken.None));
        Assert.Empty(await repository.GetMessagesAsync(owner, Guid.NewGuid(), null, 10, CancellationToken.None));
    }

    [PostgresFact]
    public async Task Metadata_retrieval_does_not_read_messages()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two", "three");
        var before = database.Commands.Snapshot().Count;

        var conversation = await ReadAsync(owner, id);

        Assert.Equal(version.Id, conversation.ProjectAgentVersionId);
        Assert.DoesNotContain(
            database.Commands.Snapshot().Skip(before),
            sql => sql.Contains("conversation_messages", StringComparison.Ordinal));
    }

    [PostgresFact]
    public async Task Retrieval_is_scoped_to_the_owning_user()
    {
        var owner = await CreateUserAsync();
        var other = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "private");

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        Assert.Null(await repository.GetByIdAsync(other, id, CancellationToken.None));
        Assert.Empty(await repository.GetMessagesAsync(other, id, null, 10, CancellationToken.None));
        Assert.Single(await repository.GetMessagesAsync(owner, id, null, 10, CancellationToken.None));
        Assert.Empty(await repository.ListByOwnerAsync(other, 0, 10, CancellationToken.None));
        Assert.Single(await repository.ListByOwnerAsync(owner, 0, 10, CancellationToken.None));
    }

    [PostgresFact]
    public async Task Append_is_scoped_to_the_owning_user()
    {
        var owner = await CreateUserAsync();
        var other = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version);
        var claim = await ClaimTurnAsync(owner, id);

        Assert.Equal(ConversationAppendStatus.NotFound, await AppendAsync(other, id, claim, "intrusion", "answer"));
        Assert.Empty(await ReadMessagesAsync(owner, id));
    }

    [PostgresFact]
    public async Task Project_agent_listing_is_owner_scoped_ordered_by_latest_activity_and_paged()
    {
        var owner = await CreateUserAsync();
        var other = await CreateUserAsync();
        var (agentA, versionA) = await CreateProjectAgentAsync();
        var (_, versionB) = await CreateProjectAgentAsync();
        var older = await StartConversationAsync(owner, versionA, "a1", "a2");
        var newer = await StartConversationAsync(owner, versionA, "a3");
        await StartConversationAsync(owner, versionB, "elsewhere");
        await StartConversationAsync(other, versionA, "someone else");

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        var all = await repository.ListByProjectAgentAsync(owner, agentA, 0, 10, CancellationToken.None);
        Assert.Equal(new[] { newer, older }, all.Select(s => s.Id));
        Assert.Equal(new[] { 1, 2 }, all.Select(s => s.MessageCount));
        Assert.All(all, s => Assert.Equal(versionA.Id, s.ProjectAgentVersionId));

        var page = await repository.ListByProjectAgentAsync(owner, agentA, 1, 1, CancellationToken.None);
        Assert.Equal(older, Assert.Single(page).Id);
        Assert.Empty(await repository.ListByProjectAgentAsync(other, Guid.NewGuid(), 0, 10, CancellationToken.None));
    }

    [PostgresFact]
    public async Task Listing_puts_the_conversation_with_the_latest_activity_first()
    {
        var owner = await CreateUserAsync();
        var (agent, version) = await CreateProjectAgentAsync();
        var older = await StartConversationAsync(owner, version, "a1", "a2");
        var newer = await StartConversationAsync(owner, version, "b1", "b2");

        var claim = await ClaimTurnAsync(owner, older);
        Assert.Equal(ConversationAppendStatus.Appended, await AppendAsync(owner, older, claim, "a3", "a4"));

        await using var read = database.Services.CreateAsyncScope();
        var repository = read.ServiceProvider.GetRequiredService<IConversationRepository>();
        var listed = await repository.ListByProjectAgentAsync(owner, agent, 0, 10, CancellationToken.None);

        Assert.Equal(new[] { older, newer }, listed.Select(s => s.Id));
        Assert.Equal(new[] { 4, 2 }, listed.Select(s => s.MessageCount));
    }

    [PostgresFact]
    public async Task Listing_rejects_invalid_paging()
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.ListByOwnerAsync(Guid.NewGuid(), -1, 10, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.ListByOwnerAsync(Guid.NewGuid(), 0, 0, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.ListByOwnerAsync(Guid.NewGuid(), 0, 101, CancellationToken.None));
    }

    [PostgresFact]
    public async Task Publishing_a_newer_version_keeps_the_stored_version_association()
    {
        var owner = await CreateUserAsync();
        var (projectAgentId, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "hello");

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
            var projectAgent = await context.ProjectAgents
                .Include(p => p.Versions)
                .SingleAsync(p => p.Id == projectAgentId);
            var newer = projectAgent.AddDraft("Newer instructions", "model", 0.3m);
            projectAgent.Activate(newer);
            await context.SaveChangesAsync();
        }

        var stored = await ReadAsync(owner, id);
        Assert.Equal(version.Id, stored.ProjectAgentVersionId);
    }

    [PostgresFact]
    public async Task Duplicate_sequence_is_rejected_by_the_database()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one");

        var failure = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => database.ExecuteAsync(
            "INSERT INTO conversation_messages (id, conversation_id, sequence, role, content, created_at_utc) "
            + $"VALUES ('{Guid.NewGuid()}', '{id}', 1, 0, 'duplicate', now())"));

        Assert.Equal("ux_conversation_messages_conversation_sequence", failure.ConstraintName);
    }

    [PostgresFact]
    public async Task Pages_walk_backwards_from_the_newest_message_without_gaps_or_duplicates()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(
            owner,
            version,
            Enumerable.Range(1, 10).Select(n => $"message {n}").ToArray());

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        var newest = await repository.GetMessagesAsync(owner, id, null, 4, CancellationToken.None);
        var middle = await repository.GetMessagesAsync(owner, id, newest[0].Sequence, 4, CancellationToken.None);
        var oldest = await repository.GetMessagesAsync(owner, id, middle[0].Sequence, 4, CancellationToken.None);
        var beyond = await repository.GetMessagesAsync(owner, id, oldest[0].Sequence, 4, CancellationToken.None);

        Assert.Equal(new[] { 7, 8, 9, 10 }, newest.Select(m => m.Sequence));
        Assert.Equal(new[] { 3, 4, 5, 6 }, middle.Select(m => m.Sequence));
        Assert.Equal(new[] { 1, 2 }, oldest.Select(m => m.Sequence));
        Assert.Empty(beyond);

        var all = oldest.Concat(middle).Concat(newest).Select(m => m.Sequence).ToList();
        Assert.Equal(Enumerable.Range(1, 10), all);
        Assert.Equal(all.Distinct().Count(), all.Count);
    }

    [PostgresFact]
    public async Task Cursor_is_strictly_exclusive_and_returns_chronological_messages()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two", "three");

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        // The cursor itself is excluded, even when it is the newest message.
        var beforeNewest = await repository.GetMessagesAsync(owner, id, 3, 10, CancellationToken.None);
        Assert.Equal(new[] { "one", "two" }, beforeNewest.Select(m => m.Content));
        Assert.Equal(new[] { 1, 2 }, beforeNewest.Select(m => m.Sequence));
    }

    [PostgresFact]
    public async Task Paged_retrieval_is_scoped_to_the_owning_user_and_validates_arguments()
    {
        var owner = await CreateUserAsync();
        var other = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two", "three");

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        Assert.Empty(await repository.GetMessagesAsync(other, id, 3, 10, CancellationToken.None));
        Assert.Empty(await repository.GetMessagesAsync(other, id, null, 10, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.GetMessagesAsync(owner, id, null, 0, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.GetMessagesAsync(owner, id, null, 501, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.GetMessagesAsync(owner, id, 0, 10, CancellationToken.None));
    }

    [PostgresFact]
    public async Task Append_outside_a_transaction_is_refused_before_anything_is_changed()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");
        var claim = await ClaimTurnAsync(owner, id);

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repository.AppendTurnAsync(owner, id, claim, null, "three", "four", CancellationToken.None));
        }

        Assert.Equal(2, (await ReadMessagesAsync(owner, id)).Count);
        Assert.Null((await ReadAsync(owner, id)).UpdatedAtUtc);
        Assert.Equal(ConversationAppendStatus.Appended, await AppendAsync(owner, id, claim, "three", "four"));
    }

    [PostgresFact]
    public async Task Preview_is_the_first_user_message_cut_to_80_characters_in_both_listings()
    {
        var owner = await CreateUserAsync();
        var (agent, version) = await CreateProjectAgentAsync();
        var longQuestion = new string('q', 200);
        var id = await StartConversationAsync(owner, version, longQuestion, "answer");

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        var byOwner = Assert.Single(await repository.ListByOwnerAsync(owner, 0, 10, CancellationToken.None));
        var byAgent = Assert.Single(await repository.ListByProjectAgentAsync(owner, agent, 0, 10, CancellationToken.None));

        Assert.Equal(id, byOwner.Id);
        Assert.Equal(new string('q', 80), byOwner.FirstMessagePreview);
        Assert.Equal(new string('q', 80), byAgent.FirstMessagePreview);
        Assert.Equal(2, byAgent.MessageCount);
    }

    [PostgresFact]
    public async Task Preview_is_null_for_a_conversation_without_messages_and_keeps_short_text_whole()
    {
        var owner = await CreateUserAsync();
        var (agent, version) = await CreateProjectAgentAsync();
        var empty = await StartConversationAsync(owner, version);
        await StartConversationAsync(owner, version, "Short question", "answer");

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var listed = await repository.ListByProjectAgentAsync(owner, agent, 0, 10, CancellationToken.None);

        var emptySummary = listed.Single(c => c.Id == empty);
        Assert.Null(emptySummary.FirstMessagePreview);
        Assert.Equal(0, emptySummary.MessageCount);
        Assert.Equal("Short question", listed.Single(c => c.Id != empty).FirstMessagePreview);
    }

    [PostgresFact]
    public async Task Preview_listings_are_one_statement_per_page_and_never_show_another_owners_message()
    {
        var owner = await CreateUserAsync();
        var other = await CreateUserAsync();
        var (agent, version) = await CreateProjectAgentAsync();
        await StartConversationAsync(owner, version, "owner private question", "answer");
        await StartConversationAsync(other, version, "other private question", "answer");

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        var before = database.Commands.Snapshot().Count;
        var ownerList = await repository.ListByProjectAgentAsync(owner, agent, 0, 10, CancellationToken.None);
        var statements = database.Commands.Snapshot().Skip(before)
            .Where(sql => sql.Contains("FROM conversations", StringComparison.Ordinal)).ToList();

        Assert.Single(statements);
        Assert.Equal("owner private question", Assert.Single(ownerList).FirstMessagePreview);

        var otherList = await repository.ListByOwnerAsync(other, 0, 10, CancellationToken.None);
        Assert.Equal("other private question", Assert.Single(otherList).FirstMessagePreview);
        Assert.Empty(await repository.ListByProjectAgentAsync(Guid.NewGuid(), agent, 0, 10, CancellationToken.None));
    }

    private async Task<Guid> StartConversationAsync(
        Guid ownerUserId,
        ProjectAgentVersion version,
        params string[] messages)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var work = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var conversation = Conversation.Create(ownerUserId, version);
        repository.Add(conversation);

        for (var index = 0; index < messages.Length; index++)
        {
            var role = index % 2 == 0 ? ConversationMessageRole.User : ConversationMessageRole.Assistant;
            context.ConversationMessages.Add(
                ConversationMessage.Create(conversation.Id, index + 1, role, messages[index]));
        }

        await work.SaveChangesAsync();

        // Keep creation timestamps strictly increasing so newest-first ordering is unambiguous.
        await Task.Delay(5);
        return conversation.Id;
    }

    private async Task<Guid> ClaimTurnAsync(Guid ownerUserId, Guid conversationId, TimeSpan? lease = null)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var claim = await repository.TryBeginTurnAsync(ownerUserId, conversationId, lease ?? Lease, CancellationToken.None);

        Assert.Equal(ConversationTurnClaimStatus.Claimed, claim.Status);
        return claim.TurnId;
    }

    // Mirrors the application's persistence step: the append and its commit run in one transaction.
    private async Task<ConversationAppendStatus> AppendAsync(
        Guid ownerUserId,
        Guid conversationId,
        Guid turnId,
        string userContent,
        string assistantContent,
        DateTimeOffset? expectedUpdatedAtUtc = null)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var work = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        return await work.ExecuteInTransactionAsync(
            async token =>
            {
                var status = await repository.AppendTurnAsync(
                    ownerUserId,
                    conversationId,
                    turnId,
                    expectedUpdatedAtUtc,
                    userContent,
                    assistantContent,
                    token);

                if (status == ConversationAppendStatus.Appended)
                {
                    await work.SaveChangesAsync(token);
                }

                return status;
            },
            status => status == ConversationAppendStatus.Appended,

            // A serialization conflict is a lost race: the transaction rolled back and nothing was stored.
            _ => ConversationAppendStatus.Conflict);
    }

    private Task InsertMessageAsync(
        Guid conversationId,
        int sequence,
        ConversationMessageRole role,
        string content,
        string messageId) =>
        database.ExecuteAsync(
            "INSERT INTO conversation_messages (id, conversation_id, sequence, role, content, created_at_utc) "
            + $"VALUES ('{messageId}', '{conversationId}', {sequence}, {(int)role}, '{content}', now())");

    private async Task<Conversation> ReadAsync(Guid ownerUserId, Guid conversationId)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var conversation = await repository.GetByIdAsync(ownerUserId, conversationId, CancellationToken.None);
        return conversation ?? throw new InvalidOperationException("Conversation was not found.");
    }

    private async Task<IReadOnlyList<ConversationMessage>> ReadMessagesAsync(
        Guid ownerUserId,
        Guid conversationId,
        int take = 100)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        return await repository.GetMessagesAsync(ownerUserId, conversationId, null, take, CancellationToken.None);
    }

    private async Task<Guid> CreateUserAsync()
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var user = User.CreateMember($"subject-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.test");
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    private async Task<(Guid ProjectAgentId, ProjectAgentVersion Version)> CreateProjectAgentAsync()
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var discipline = Discipline.Create($"Discipline {Guid.NewGuid():N}");
        var project = Project.Create($"Project {Guid.NewGuid():N}");
        context.AddRange(discipline, project);
        await context.SaveChangesAsync();

        var agent = Agent.Create($"Agent {Guid.NewGuid():N}", null, discipline.Id);
        var source = agent.AddDraft("Base instructions", "model", 0.2m);
        agent.Activate(source);
        context.Agents.Add(agent);
        await context.SaveChangesAsync();

        var projectAgent = ProjectAgent.Create(project.Id, agent.Id);
        var version = projectAgent.InitializeVersion(source);
        context.ProjectAgents.Add(projectAgent);
        await context.SaveChangesAsync();
        return (projectAgent.Id, version);
    }
}
