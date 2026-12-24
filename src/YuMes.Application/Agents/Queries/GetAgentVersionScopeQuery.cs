using Mediator;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentVersionScopeQuery(Guid AgentId, bool ProjectVersions = false) : IQuery<AgentDetails?>;

public sealed class GetAgentVersionScopeHandler(
    IApplicationContext context,
    IUserRepository users,
    ProjectManagementAccess access,
    IAgentRepository agents,
    IProjectAgentRepository assignments,
    IDisciplineRepository disciplines,
    ISender sender)
    : IQueryHandler<GetAgentVersionScopeQuery, AgentDetails?>
{
    public async ValueTask<AgentDetails?> Handle(GetAgentVersionScopeQuery query, CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return null;
        }

        if (user.Role == UserRole.Owner && !query.ProjectVersions)
        {
            return await sender.Send(new GetAgentQuery(query.AgentId, CatalogOnly: true), token);
        }

        if (context.ProjectId is not Guid projectId ||
            await access.GetAsync(projectId, user, token) is not { } project)
        {
            return null;
        }

        var agent = await agents.GetIdentityByIdAsync(query.AgentId, token);

        if (agent is null)
        {
            return null;
        }

        var assignment = await assignments.GetTrackedAsync(project.Id, agent.Id, token);
        var discipline = await disciplines.GetByIdAsync(agent.DisciplineId, token);
        return ProjectAgentDetails.From(agent, project, assignment, discipline?.Name);
    }
}
