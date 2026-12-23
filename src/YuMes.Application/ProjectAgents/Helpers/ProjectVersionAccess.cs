using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Helpers;

internal static class ProjectVersionAccess
{
    internal static async Task<bool> CanManageAsync(
        Guid projectId,
        IApplicationContext context,
        IUserRepository users,
        IProjectRepository projects,
        CancellationToken token)
    {
        if (context.UserId is not Guid userId || context.ProjectId != projectId)
        {
            return false;
        }

        var user = await users.GetByIdAsync(userId, token);

        if (user is null || !user.IsActive)
        {
            return false;
        }

        return user.Role == UserRole.Owner
            ? await projects.GetByIdAsync(projectId, token) is not null
            : await projects.IsManagerAsync(projectId, userId, token);
    }
}
