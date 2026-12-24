using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Tests.Entities;

public class ConversationTests
{
    [Fact]
    public void Create_associates_the_owner_with_an_active_configured_version()
    {
        var owner = Guid.NewGuid();
        var (_, _, version) = ActiveProjectVersion();

        var conversation = Conversation.Create(owner, version);

        Assert.Equal(owner, conversation.OwnerUserId);
        Assert.Equal(version.Id, conversation.ProjectAgentVersionId);
        Assert.Empty(conversation.LoadedMessages);
        Assert.Null(conversation.UpdatedAtUtc);
    }

    [Fact]
    public void Create_rejects_an_empty_owner()
    {
        var (_, _, version) = ActiveProjectVersion();

        Assert.Throws<ArgumentException>(() => Conversation.Create(Guid.Empty, version));
    }

    [Fact]
    public void Create_rejects_draft_and_archived_versions()
    {
        var (_, assignment, initial) = ActiveProjectVersion();
        var draft = assignment.AddDraft("Revised instructions", "model", 0.3m);
        var owner = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => Conversation.Create(owner, draft));

        assignment.Activate(draft);
        Assert.Equal(AgentVersionStatus.Archived, initial.Status);
        Assert.Throws<ArgumentException>(() => Conversation.Create(owner, initial));
    }

    [Fact]
    public void Last_message_sequence_advances_with_each_message_and_ignores_rejected_ones()
    {
        var (_, _, version) = ActiveProjectVersion();
        var conversation = Conversation.Create(Guid.NewGuid(), version);
        Assert.Equal(0, conversation.LastMessageSequence);

        conversation.AddMessage(ConversationMessageRole.User, "one");
        Assert.Throws<ArgumentException>(() => conversation.AddMessage(ConversationMessageRole.Assistant, " "));
        var next = conversation.AddMessage(ConversationMessageRole.Assistant, "two");

        Assert.Equal(2, next.Sequence);
        Assert.Equal(2, conversation.LastMessageSequence);
    }

    [Fact]
    public void Messages_are_appended_in_order_with_user_and_assistant_roles()
    {
        var (_, _, version) = ActiveProjectVersion();
        var conversation = Conversation.Create(Guid.NewGuid(), version);

        var question = conversation.AddMessage(ConversationMessageRole.User, "  What changed?  ");
        var answer = conversation.AddMessage(ConversationMessageRole.Assistant, "The scope narrowed.");

        Assert.Equal(new[] { question, answer }, conversation.LoadedMessages);
        Assert.Equal(new[] { 1, 2 }, conversation.LoadedMessages.Select(m => m.Sequence));
        Assert.Equal(
            new[] { ConversationMessageRole.User, ConversationMessageRole.Assistant },
            conversation.LoadedMessages.Select(m => m.Role));
        Assert.All(conversation.LoadedMessages, m => Assert.Equal(conversation.Id, m.ConversationId));
        Assert.Equal("What changed?", question.Content);
        Assert.NotNull(conversation.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Message_content_must_not_be_blank(string content)
    {
        var conversation = NewConversation();

        Assert.Throws<ArgumentException>(() => conversation.AddMessage(ConversationMessageRole.User, content));
        Assert.Empty(conversation.LoadedMessages);
        Assert.Null(conversation.UpdatedAtUtc);
    }

    [Fact]
    public void Message_content_rejects_null_characters()
    {
        var conversation = NewConversation();

        Assert.Throws<ArgumentException>(() => conversation.AddMessage(ConversationMessageRole.User, "bad\0text"));
        Assert.Throws<ArgumentException>(() => conversation.AddMessage(ConversationMessageRole.Assistant, "bad\0text"));
        Assert.Empty(conversation.LoadedMessages);
    }

    [Fact]
    public void User_content_accepts_the_limit_and_rejects_one_character_more()
    {
        var conversation = NewConversation();

        var accepted = conversation.AddMessage(ConversationMessageRole.User, new string('x', ConversationMessage.UserContentLimit));
        Assert.Equal(ConversationMessage.UserContentLimit, accepted.Content.Length);
        Assert.Throws<ArgumentException>(() =>
            conversation.AddMessage(ConversationMessageRole.User, new string('x', ConversationMessage.UserContentLimit + 1)));
        Assert.Single(conversation.LoadedMessages);
    }

    [Fact]
    public void Assistant_content_accepts_the_limit_and_rejects_one_character_more()
    {
        var conversation = NewConversation();

        var accepted = conversation.AddMessage(ConversationMessageRole.Assistant, new string('x', ConversationMessage.AssistantContentLimit));
        Assert.Equal(ConversationMessage.AssistantContentLimit, accepted.Content.Length);
        Assert.Throws<ArgumentException>(() =>
            conversation.AddMessage(ConversationMessageRole.Assistant, new string('x', ConversationMessage.AssistantContentLimit + 1)));
        Assert.Single(conversation.LoadedMessages);
    }

    [Theory]
    [InlineData(ConversationMessageRole.User, "  hello  ", true, "hello")]
    [InlineData(ConversationMessageRole.User, "", false, null)]
    [InlineData(ConversationMessageRole.User, "bad\0text", false, null)]
    [InlineData(ConversationMessageRole.Assistant, "reply", true, "reply")]
    [InlineData((ConversationMessageRole)99, "hello", false, null)]
    public void Content_can_be_validated_without_throwing(
        ConversationMessageRole role,
        string content,
        bool valid,
        string? expected)
    {
        var result = ConversationMessage.TryNormalizeContent(role, content, out var normalized);

        Assert.Equal(valid, result);
        Assert.Equal(expected, normalized);
    }

    [Fact]
    public void Content_validation_uses_the_role_specific_limits()
    {
        var overUser = new string('x', ConversationMessage.UserContentLimit + 1);
        var overAssistant = new string('x', ConversationMessage.AssistantContentLimit + 1);

        Assert.False(ConversationMessage.TryNormalizeContent(ConversationMessageRole.User, overUser, out _));
        Assert.True(ConversationMessage.TryNormalizeContent(ConversationMessageRole.Assistant, overUser, out _));
        Assert.False(ConversationMessage.TryNormalizeContent(ConversationMessageRole.Assistant, overAssistant, out _));
        Assert.False(ConversationMessage.TryNormalizeContent(ConversationMessageRole.User, null, out _));
    }

    [Fact]
    public void Message_role_must_be_defined()
    {
        var conversation = NewConversation();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            conversation.AddMessage((ConversationMessageRole)99, "Hello"));
        Assert.Empty(conversation.LoadedMessages);
    }

    [Fact]
    public void Publishing_a_newer_version_does_not_change_existing_associations()
    {
        var (_, assignment, initial) = ActiveProjectVersion();
        var owner = Guid.NewGuid();
        var existing = Conversation.Create(owner, initial);
        existing.AddMessage(ConversationMessageRole.User, "Start with the current plan.");

        var newer = assignment.AddDraft("Newer instructions", "model", 0.4m);
        assignment.Activate(newer);

        Assert.Equal(AgentVersionStatus.Archived, initial.Status);
        Assert.Equal(AgentVersionStatus.Active, newer.Status);
        Assert.Equal(initial.Id, existing.ProjectAgentVersionId);
        Assert.Equal(owner, existing.OwnerUserId);
        Assert.Single(existing.LoadedMessages);

        var later = Conversation.Create(owner, newer);
        Assert.Equal(newer.Id, later.ProjectAgentVersionId);
        Assert.Equal(initial.Id, existing.ProjectAgentVersionId);
    }

    private static Conversation NewConversation()
    {
        var (_, _, version) = ActiveProjectVersion();
        return Conversation.Create(Guid.NewGuid(), version);
    }

    private static (Agent Agent, ProjectAgent Assignment, ProjectAgentVersion Version) ActiveProjectVersion()
    {
        var agent = Agent.Create("Architect", null, Guid.NewGuid());
        var source = agent.AddDraft("Base instructions", "model", 0.2m);
        agent.Activate(source);
        var assignment = ProjectAgent.Create(Guid.NewGuid(), agent.Id);
        var version = assignment.InitializeVersion(source);
        return (agent, assignment, version);
    }
}
