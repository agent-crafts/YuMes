using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Services;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Projects.Queries;

public sealed class ListProjectMembersHandler(
    IProjectRepository projects,
    IUserRepository users,
    IApplicationContext context)
{
    public async Task<IReadOnlyList<ProjectMemberSummary>> HandleAsync(Guid projectId, CancellationToken token = default)
    {
        if (context.UserId is not Guid userId)
        {
            return [];
        }

        var user = await users.GetByIdAsync(userId, token);

        if (user is null || !user.IsActive)
        {
            return [];
        }

        if (user.Role != UserRole.Owner && !await projects.IsManagerAsync(projectId, userId, token))
        {
            return [];
        }

        return await projects.ListMembersAsync(projectId, token);
    }
}
