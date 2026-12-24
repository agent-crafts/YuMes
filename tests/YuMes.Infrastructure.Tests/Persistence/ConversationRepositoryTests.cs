using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Tests.Persistence;

public class ConversationRepositoryTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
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

        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var conversation = await repository.GetAsync(owner, id, CancellationToken.None);
        var messages = await repository.ListRecentMessagesAsync(owner, id, 10, CancellationToken.None);

        Assert.NotNull(conversation);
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
    public async Task Appends_continue_the_sequence_without_loading_existing_messages()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");
        var before = database.Commands.Snapshot().Count;

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
            var work = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var conversation = await repository.GetForUpdateAsync(owner, id, CancellationToken.None);

            Assert.NotNull(conversation);
            Assert.Empty(conversation.LoadedMessages);
            Assert.Equal(2, conversation.LastMessageSequence);
            var appended = conversation.AddMessage(ConversationMessageRole.User, "three");
            await work.SaveChangesAsync();
            Assert.Equal(3, appended.Sequence);
        }

        // Neither the load nor the save read any stored message.
        Assert.DoesNotContain(
            database.Commands.Snapshot().Skip(before),
            sql => sql.Contains("SELECT", StringComparison.Ordinal)
                && sql.Contains("FROM conversation_messages", StringComparison.Ordinal));

        var stored = await ReadAsync(owner, id);
        var messages = await ReadMessagesAsync(owner, id);
        Assert.Equal(3, stored.LastMessageSequence);
        Assert.Equal(new[] { 1, 2, 3 }, messages.Select(m => m.Sequence));
        Assert.Equal("three", messages[2].Content);
        Assert.NotNull(stored.UpdatedAtUtc);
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
        Assert.Equal(300, (await ReadAsync(owner, id)).LastMessageSequence);
    }

    [PostgresFact]
    public async Task Recent_retrieval_rejects_invalid_limits_and_unknown_conversations()
    {
        var owner = await CreateUserAsync();
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.ListRecentMessagesAsync(owner, Guid.NewGuid(), 0, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            repository.ListRecentMessagesAsync(owner, Guid.NewGuid(), 501, CancellationToken.None));
        Assert.Empty(await repository.ListRecentMessagesAsync(owner, Guid.NewGuid(), 10, CancellationToken.None));
    }

    [PostgresFact]
    public async Task Metadata_retrieval_does_not_read_messages()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two", "three");
        var before = database.Commands.Snapshot().Count;

        var conversation = await ReadAsync(owner, id);

        Assert.Equal(3, conversation.LastMessageSequence);
        Assert.Empty(conversation.LoadedMessages);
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

        Assert.Null(await repository.GetAsync(other, id, CancellationToken.None));
        Assert.Null(await repository.GetForUpdateAsync(other, id, CancellationToken.None));
        Assert.Empty(await repository.ListRecentMessagesAsync(other, id, 10, CancellationToken.None));
        Assert.Single(await repository.ListRecentMessagesAsync(owner, id, 10, CancellationToken.None));
        Assert.Empty(await repository.ListByOwnerAsync(other, 0, 10, CancellationToken.None));
        Assert.Single(await repository.ListByOwnerAsync(owner, 0, 10, CancellationToken.None));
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

        await using (var scope = database.Services.CreateAsyncScope())
        {
            var conversation = await LoadTrackedAsync(scope, owner, older);
            conversation.AddMessage(ConversationMessageRole.User, "a3");
            conversation.AddMessage(ConversationMessageRole.Assistant, "a4");
            Assert.True(await TrySaveAsync(scope));
        }

        await using var read = database.Services.CreateAsyncScope();
        var repository = read.ServiceProvider.GetRequiredService<IConversationRepository>();
        var listed = await repository.ListByProjectAgentAsync(owner, agent, 0, 10, CancellationToken.None);

        Assert.Equal(new[] { older, newer }, listed.Select(s => s.Id));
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
    public async Task Stale_writer_cannot_overwrite_history_appended_since_it_was_loaded()
    {
        var owner = await CreateUserAsync();
        var (_, version) = await CreateProjectAgentAsync();
        var id = await StartConversationAsync(owner, version, "one", "two");

        await using var firstScope = database.Services.CreateAsyncScope();
        await using var secondScope = database.Services.CreateAsyncScope();
        var first = await LoadTrackedAsync(firstScope, owner, id);
        var second = await LoadTrackedAsync(secondScope, owner, id);
        first.AddMessage(ConversationMessageRole.User, "writer one");
        second.AddMessage(ConversationMessageRole.User, "writer two");

        var firstSaved = await TrySaveAsync(firstScope);
        var secondSaved = await TrySaveAsync(secondScope);

        Assert.True(firstSaved);
        Assert.False(secondSaved);
        var messages = await ReadMessagesAsync(owner, id);
        Assert.Equal(new[] { 1, 2, 3 }, messages.Select(m => m.Sequence));
        Assert.Equal("writer one", messages[2].Content);
        Assert.Equal(3, (await ReadAsync(owner, id)).LastMessageSequence);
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

    private async Task<Guid> StartConversationAsync(
        Guid ownerUserId,
        ProjectAgentVersion version,
        params string[] messages)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var work = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var conversation = Conversation.Create(ownerUserId, version);

        for (var index = 0; index < messages.Length; index++)
        {
            var role = index % 2 == 0 ? ConversationMessageRole.User : ConversationMessageRole.Assistant;
            conversation.AddMessage(role, messages[index]);
        }

        repository.Add(conversation);
        await work.SaveChangesAsync();

        // Keep creation timestamps strictly increasing so newest-first ordering is unambiguous.
        await Task.Delay(5);
        return conversation.Id;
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
        var conversation = await repository.GetAsync(ownerUserId, conversationId, CancellationToken.None);
        return conversation ?? throw new InvalidOperationException("Conversation was not found.");
    }

    private async Task<IReadOnlyList<ConversationMessage>> ReadMessagesAsync(
        Guid ownerUserId,
        Guid conversationId,
        int take = 100)
    {
        await using var scope = database.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        return await repository.ListRecentMessagesAsync(ownerUserId, conversationId, take, CancellationToken.None);
    }

    private static async Task<Conversation> LoadTrackedAsync(
        AsyncServiceScope scope,
        Guid ownerUserId,
        Guid conversationId)
    {
        var repository = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var conversation = await repository.GetForUpdateAsync(ownerUserId, conversationId, CancellationToken.None);
        return conversation ?? throw new InvalidOperationException("Conversation was not found.");
    }

    private static Task<bool> TrySaveAsync(AsyncServiceScope scope)
    {
        var work = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        return work.ExecuteInTransactionAsync(
            async token =>
            {
                await work.SaveChangesAsync(token);
                return true;
            },
            saved => saved,
            _ => false);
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
