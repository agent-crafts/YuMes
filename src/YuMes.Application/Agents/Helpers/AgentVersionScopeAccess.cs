using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Helpers;

public sealed class AgentVersionScopeAccess(
    IApplicationContext context,
    IUserRepository users,
    ProjectManagementAccess projects)
{
    internal async Task<AgentVersionScope?> ResolveExplicitAsync(Guid? projectId, CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return null;
        }

        if (projectId is null)
        {
            return user.Role == UserRole.Owner ? new AgentVersionScope(user, null) : null;
        }

        var project = await projects.GetAsync(projectId.Value, user, token);
        return project is null ? null : new AgentVersionScope(user, project);
    }

    internal async Task<AgentVersionScope?> ResolveAsync(
        bool projectVersions,
        CancellationToken token,
        Guid? explicitProjectId = null)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return null;
        }

        if (user.Role == UserRole.Owner && !projectVersions && !explicitProjectId.HasValue)
        {
            return new AgentVersionScope(user, null);
        }

        if ((explicitProjectId ?? context.ProjectId) is not Guid projectId ||
            await projects.GetAsync(projectId, user, token) is not { } project)
        {
            return null;
        }

        return new AgentVersionScope(user, project);
    }
}

internal sealed record AgentVersionScope(User User, Project? Project)
{
    public bool MatchesExpectedProject(Guid? expectedProjectId) => Project?.Id == expectedProjectId;
}
