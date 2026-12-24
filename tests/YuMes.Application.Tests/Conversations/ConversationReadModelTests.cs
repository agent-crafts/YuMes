using YuMes.Application.Conversations.Enums;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tests.Conversations;

public sealed class ConversationReadModelTests
{
    [Fact]
    public async Task Empty_conversation_and_list_return_empty_read_models()
    {
        var world = new ConversationWorld();
        var member = world.AddMember();
        var agent = world.AddAgent();
        world.SignIn(member);
        Assert.Empty((await world.List(agent.Id)).Items);

        var id = (await world.Create(agent.Id)).ConversationId!.Value;

        var detail = (await world.Get(agent.Id, id)).Conversation!;
        var list = await world.List(agent.Id);

        Assert.Empty(detail.Messages);
        Assert.False(detail.HasOlderMessages);
        Assert.Null(detail.OlderMessagesBeforeSequence);
        Assert.Single(list.Items);
        Assert.Equal(0, list.Items[0].MessageCount);
    }

    [Theory]
    [InlineData(199, false, null)]
    [InlineData(200, false, null)]
    [InlineData(201, true, 2)]
    public async Task Display_pages_report_older_message_cursor_at_window_boundary(
        int count,
        bool expectedOlder,
        int? expectedCursor)
    {
        var (world, agent, id) = await StartAsync();
        for (var sequence = 1; sequence <= count; sequence++)
        {
            world.Seed(id, ConversationMessageRole.User, $"message-{sequence}");
        }

        var current = (await world.Get(agent.Id, id)).Conversation!;
        Assert.Equal(expectedOlder, current.HasOlderMessages);
        Assert.Equal(expectedCursor, current.OlderMessagesBeforeSequence);
        Assert.Equal(count > 200 ? 200 : count, current.Messages.Count);

        if (expectedCursor is int cursor)
        {
            var older = (await world.Get(agent.Id, id, beforeSequence: cursor)).Conversation!;
            Assert.False(older.HasOlderMessages);
            Assert.Null(older.OlderMessagesBeforeSequence);
            Assert.Equal(
                Enumerable.Range(1, count),
                older.Messages.Concat(current.Messages).Select(message => message.Sequence));
        }
    }

    [Fact]
    public async Task Older_page_cursor_is_exclusive_and_does_not_duplicate_messages()
    {
        var (world, agent, id) = await StartAsync();
        for (var sequence = 1; sequence <= 450; sequence++)
        {
            world.Seed(id, ConversationMessageRole.User, $"message-{sequence}");
        }

        var newest = (await world.Get(agent.Id, id)).Conversation!;
        var middle = (await world.Get(
            agent.Id, id, beforeSequence: newest.OlderMessagesBeforeSequence)).Conversation!;
        var oldest = (await world.Get(
            agent.Id, id, beforeSequence: middle.OlderMessagesBeforeSequence)).Conversation!;

        var all = oldest.Messages.Concat(middle.Messages).Concat(newest.Messages).Select(message => message.Sequence);
        Assert.Equal(Enumerable.Range(1, 450), all);
        Assert.False(oldest.HasOlderMessages);
        Assert.Null(oldest.OlderMessagesBeforeSequence);
    }

    [Fact]
    public async Task Missing_version_metadata_does_not_hide_conversation_summary()
    {
        var (world, agent, _) = await StartAsync();
        world.SummaryOverride =
        [
            new ConversationSummary(Guid.NewGuid(), Guid.NewGuid(), 0, DateTimeOffset.UtcNow, null)
        ];

        var result = await world.List(agent.Id);

        Assert.Equal(ConversationStatus.Succeeded, result.Status);
        Assert.Null(Assert.Single(result.Items).Version);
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
