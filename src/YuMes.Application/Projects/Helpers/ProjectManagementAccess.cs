using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;
using YuMes.Domain.Enums;

namespace YuMes.Application.Projects.Helpers;

public sealed class ProjectManagementAccess(
    IApplicationContext application,
    IProjectRepository projects,
    IUserRepository users)
{
    public async Task<Project?> GetAsync(
        Guid projectId,
        CancellationToken token)
    {
        if (application.UserId is not Guid userId)
        {
            return null;
        }

        var user = await users.GetByIdAsync(userId, token);
        return await GetAsync(projectId, user, token);
    }

    internal async Task<Project?> GetAsync(Guid projectId, User? user, CancellationToken token)
    {
        if (user is null || !user.IsActive || application.UserId != user.Id)
        {
            return null;
        }

        if (user.Role != UserRole.Owner &&
            !await projects.IsManagerAsync(projectId, user.Id, token))
        {
            return null;
        }

        return await projects.GetByIdAsync(projectId, token);
    }

    public async Task<bool> CanManageCurrentProjectAsync(
        Guid projectId,
        CancellationToken token)
    {
        if (application.ProjectId != projectId)
        {
            return false;
        }

        return await GetAsync(projectId, token) is not null;
    }
}
