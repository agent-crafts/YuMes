using YuMes.Agentic.Context;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Playground;

internal static class PlaygroundContextBuilder
{
    internal static async Task<AgentContext?> BuildAsync(
        Guid userId,
        Guid projectId,
        IUserRepository users,
        IProjectRepository projects,
        CancellationToken token)
    {
        var user = await users.GetByIdAsync(userId, token);
        var project = await projects.GetByIdAsync(projectId, token);

        if (user is null || !user.IsActive || project is null || !project.IsActive)
        {
            return null;
        }

        var role = UserRole.Owner;

        if (user.Role != UserRole.Owner)
        {
            if (!await projects.IsAssignedAsync(projectId, userId, token))
            {
                return null;
            }

            role = await projects.IsManagerAsync(projectId, userId, token)
                ? UserRole.ProjectManager
                : UserRole.User;
        }

        var items = new List<ContextItem>();

        if (!string.IsNullOrWhiteSpace(user.DisplayName)
            && !user.DisplayName.Contains('@'))
        {
            items.Add(new("user.displayName", user.DisplayName));
        }

        items.Add(new("user.projectRole", role.ToString()));
        items.Add(new("project.name", project.Name));

        if (!string.IsNullOrWhiteSpace(project.Description))
        {
            items.Add(new("project.description", project.Description));
        }

        return new AgentContext { Items = items };
    }
}
