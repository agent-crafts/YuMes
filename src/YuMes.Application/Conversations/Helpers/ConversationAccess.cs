using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Helpers;

internal sealed record ConversationScope(Guid UserId, ProjectAgent Assignment);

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
}
