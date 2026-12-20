using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Projects.Queries;

public sealed class CheckProjectManagementHandler(IProjectRepository projects)
{
    public Task<bool> HandleAsync(Guid projectId, Guid userId, CancellationToken token = default) =>
        projects.IsManagerAsync(projectId, userId, token);
}
