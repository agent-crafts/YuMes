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
    Conflict,

    // Another turn of the same conversation is already running; nothing was executed.
    Busy,

    // The agent produced no persistable response; nothing was stored.
    InvalidResponse,

    // Upgrade only: the conversation already runs on the newest active version, so there is nothing to upgrade to.
    UpToDate,

    ProjectChanged
}
