namespace YuMes.Application.Conversations.Enums;

public enum ConversationStatus
{
    Succeeded,

    // Missing, not owned, outside the current project or agent, or no longer authorized.
    // These cases are deliberately indistinguishable.
    NotFound,

    // The caller is authorized for the agent, but it has no active, configured version to start a conversation with.
    Unavailable,
    InvalidInput,
    Conflict
}
