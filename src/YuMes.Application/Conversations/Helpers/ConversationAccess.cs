using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Helpers;

internal sealed record ConversationScope(Guid UserId, ProjectAgent Assignment);

internal sealed record AuthorizedConversation(ConversationScope Scope, Conversation Conversation);

internal static class ConversationAccess
{
    // The caller identity and project always come from the application context, never from the request.
    // Access is re-evaluated from current state on every call, so revoked membership, a deactivated user or a
    // disabled agent takes effect immediately. Returns null for every kind of denial.
    internal static async Task<ConversationScope?> AuthorizeAsync(
        Guid agentId,
        IApplicationContext context,
        IProjectAgentRepository projectAgents,
        CancellationToken token)
    {
        if (agentId == Guid.Empty || context.UserId is not Guid userId || context.ProjectId is not Guid projectId)
        {
            return null;
        }

        if (!await projectAgents.IsEnabledForUserAsync(projectId, agentId, userId, token))
        {
            return null;
        }

        var assignment = await projectAgents.GetTrackedAsync(projectId, agentId, token);

        return assignment is null ? null : new ConversationScope(userId, assignment);
    }

    // Loads the caller's own conversation only after authorization succeeds, and only when its stored version belongs
    // to this project's assignment of the requested agent. Returns null for every kind of denial.
    internal static async Task<AuthorizedConversation?> GetConversationAsync(
        Guid agentId,
        Guid conversationId,
        IApplicationContext context,
        IProjectAgentRepository projectAgents,
        IConversationRepository conversations,
        CancellationToken token)
    {
        var scope = await AuthorizeAsync(agentId, context, projectAgents, token);

        if (scope is null)
        {
            return null;
        }

        var conversation = await conversations.GetByIdAsync(scope.UserId, conversationId, token);

        if (conversation is null || !scope.Assignment.Versions.Any(v => v.Id == conversation.ProjectAgentVersionId))
        {
            return null;
        }

        return new AuthorizedConversation(scope, conversation);
    }
}
