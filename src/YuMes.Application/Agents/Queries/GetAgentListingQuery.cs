using Mediator;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentListingQuery(bool CatalogOnly = false) : IQuery<AgentListingResult>;

public sealed record AgentListingResult(
    Project? Project,
    IReadOnlyList<AgentSummary>? CatalogAgents,
    IReadOnlyList<ProjectAgentSummary>? ProjectAgents)
{
    public IReadOnlyDictionary<Guid, int>? ProjectAgentToolCounts =>
        ProjectAgents?.ToDictionary(agent => agent.Id, agent => agent.ActiveToolCount);
}

public sealed class GetAgentListingHandler(
    IApplicationContext context,
    IUserRepository users,
    ProjectManagementAccess access,
    IAgentRepository agents)
    : IQueryHandler<GetAgentListingQuery, AgentListingResult>
{
    public async ValueTask<AgentListingResult> Handle(GetAgentListingQuery query, CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return new AgentListingResult(null, null, null);
        }

        if (query.CatalogOnly)
        {
            return user.Role == UserRole.Owner
                ? new AgentListingResult(null, await agents.ListAsync(token), null)
                : new AgentListingResult(null, null, null);
        }

        var project = context.ProjectId is Guid projectId
            ? await access.GetAsync(projectId, user, token)
            : null;

        if (project is not null)
        {
            return new AgentListingResult(
                project,
                await agents.ListAsync(token),
                await agents.ListForProjectAsync(project.Id, token));
        }

        if (user.Role != UserRole.Owner)
        {
            return new AgentListingResult(null, null, null);
        }

        return new AgentListingResult(null, await agents.ListAsync(token), null);
    }
}
