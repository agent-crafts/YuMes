using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectMcpServers.Helpers;

public sealed class ProjectMcpAccess(IApplicationContext application, IProjectRepository projects)
{
    public async Task<Project?> GetAsync(Guid projectId, bool isOwner, CancellationToken token)
    {
        if (!isOwner && (application.UserId is not Guid userId ||
            !await projects.IsManagerAsync(projectId, userId, token))) return null;
        return await projects.GetByIdAsync(projectId, token);
    }
}
