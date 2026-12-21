using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectAgents.Queries;

public sealed record ListProjectAgentsQuery(Guid ProjectId, bool IsOwner) : IQuery<IReadOnlyList<ProjectAgentSummary>?>;

public sealed class ListProjectAgentsHandler(ProjectMcpAccess access, IAgentRepository agents)
    : IQueryHandler<ListProjectAgentsQuery, IReadOnlyList<ProjectAgentSummary>?>
{
    public async ValueTask<IReadOnlyList<ProjectAgentSummary>?> Handle(ListProjectAgentsQuery query, CancellationToken token)
    {
        if (await access.GetAsync(query.ProjectId, query.IsOwner, token) is null) return null;
        return await agents.ListForProjectAsync(query.ProjectId, token);
    }
}
