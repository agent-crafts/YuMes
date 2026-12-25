using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Helpers;

internal sealed record ConversationScope(Guid UserId, ProjectAgent Assignment);

internal sealed record AuthorizedConversation(ConversationScope Scope, Conversation Conversation);

internal static class ConversationAccess
{
    internal static async Task<bool> ValidateProjectAsync(
        Guid? projectId,
        bool explicitScope,
        IApplicationContext context,
        IUserRepository users,
        IProjectRepository projects,
        CancellationToken token)
    {
        if (projectId is not Guid id || id == Guid.Empty ||
            (!explicitScope && context.ProjectId != id) ||
            context.UserId is not Guid userId)
        {
            return false;
        }

        var user = await users.GetByIdAsync(userId, token);
        var project = await projects.GetByIdAsync(id, token);

        return user is { IsActive: true } && project is { IsActive: true };
    }

    // The caller identity comes from the application context; explicit project scope is authorized against current membership.
    // Access is re-evaluated from current state on every call, so revoked membership, a deactivated user or a
    // disabled agent takes effect immediately. Returns null for every kind of denial.
    internal static async Task<ConversationScope?> AuthorizeAsync(
        Guid agentId,
        IApplicationContext context,
        IProjectAgentRepository projectAgents,
        CancellationToken token, Guid? explicitProjectId = null)
    {
        if (agentId == Guid.Empty || context.UserId is not Guid userId || (explicitProjectId ?? context.ProjectId) is not Guid projectId)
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
        CancellationToken token, Guid? explicitProjectId = null)
    {
        var scope = await AuthorizeAsync(agentId, context, projectAgents, token, explicitProjectId);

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
