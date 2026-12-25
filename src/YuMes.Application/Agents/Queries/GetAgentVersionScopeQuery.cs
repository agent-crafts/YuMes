using Mediator;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentVersionScopeQuery(Guid AgentId, bool ProjectVersions = false, Guid? ProjectId = null) : IQuery<AgentDetails?>;

public sealed class GetAgentVersionScopeHandler(
    AgentVersionScopeAccess scopeAccess,
    IAgentRepository agents,
    IProjectAgentRepository assignments,
    IDisciplineRepository disciplines,
    ISender sender)
    : IQueryHandler<GetAgentVersionScopeQuery, AgentDetails?>
{
    public async ValueTask<AgentDetails?> Handle(GetAgentVersionScopeQuery query, CancellationToken token)
    {
        var scope = await scopeAccess.ResolveAsync(query.ProjectVersions, token, query.ProjectId);

        if (scope is null)
        {
            return null;
        }

        if (scope.Project is null)
        {
            return await sender.Send(new GetAgentQuery(query.AgentId, CatalogOnly: true), token);
        }

        var agent = await agents.GetIdentityByIdAsync(query.AgentId, token);

        if (agent is null)
        {
            return null;
        }

        var assignment = await assignments.GetTrackedAsync(scope.Project.Id, agent.Id, token);
        var discipline = await disciplines.GetByIdAsync(agent.DisciplineId, token);
        return ProjectAgentDetails.From(agent, scope.Project, assignment, discipline?.Name);
    }
}
