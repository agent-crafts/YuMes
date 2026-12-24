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
    public void Message_is_created_with_its_conversation_sequence_and_normalized_content()
    {
        var conversationId = Guid.NewGuid();

        var message = ConversationMessage.Create(conversationId, 3, ConversationMessageRole.User, "  What changed?  ");

        Assert.Equal(conversationId, message.ConversationId);
        Assert.Equal(3, message.Sequence);
        Assert.Equal(ConversationMessageRole.User, message.Role);
        Assert.Equal("What changed?", message.Content);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Message_sequence_must_start_at_one(int sequence)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ConversationMessage.Create(Guid.NewGuid(), sequence, ConversationMessageRole.User, "Hello"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bad\0text")]
    public void Message_rejects_blank_or_control_character_content(string content)
    {
        Assert.Throws<ArgumentException>(() =>
            ConversationMessage.Create(Guid.NewGuid(), 1, ConversationMessageRole.User, content));
    }

    [Fact]
    public void Message_content_limits_depend_on_the_role()
    {
        var conversationId = Guid.NewGuid();
        var acceptedUser = new string('x', ConversationMessage.UserContentLimit);
        var overUser = new string('x', ConversationMessage.UserContentLimit + 1);
        var overAssistant = new string('x', ConversationMessage.AssistantContentLimit + 1);

        Assert.Equal(acceptedUser, ConversationMessage.Create(conversationId, 1, ConversationMessageRole.User, acceptedUser).Content);
        Assert.Throws<ArgumentException>(() =>
            ConversationMessage.Create(conversationId, 1, ConversationMessageRole.User, overUser));
        Assert.Throws<ArgumentException>(() =>
            ConversationMessage.Create(conversationId, 1, ConversationMessageRole.Assistant, overAssistant));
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
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ConversationMessage.Create(Guid.NewGuid(), 1, (ConversationMessageRole)99, "Hello"));
    }

    [Fact]
    public void Publishing_a_newer_version_does_not_change_existing_associations()
    {
        var (_, assignment, initial) = ActiveProjectVersion();
        var owner = Guid.NewGuid();
        var existing = Conversation.Create(owner, initial);

        var newer = assignment.AddDraft("Newer instructions", "model", 0.4m);
        assignment.Activate(newer);

        Assert.Equal(AgentVersionStatus.Archived, initial.Status);
        Assert.Equal(AgentVersionStatus.Active, newer.Status);
        Assert.Equal(initial.Id, existing.ProjectAgentVersionId);
        Assert.Equal(owner, existing.OwnerUserId);

        var later = Conversation.Create(owner, newer);
        Assert.Equal(newer.Id, later.ProjectAgentVersionId);
        Assert.Equal(initial.Id, existing.ProjectAgentVersionId);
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
