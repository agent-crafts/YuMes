using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Queries;

public sealed record GetProjectAgentScopeQuery(Guid? ProjectId, bool IsOwner) : IQuery<Project?>;

public sealed class GetProjectAgentScopeHandler(ProjectMcpAccess access, IApplicationContext application)
    : IQueryHandler<GetProjectAgentScopeQuery, Project?>
{
    public async ValueTask<Project?> Handle(GetProjectAgentScopeQuery query, CancellationToken token) =>
        (query.ProjectId ?? application.ProjectId) is Guid id
            ? await access.GetAsync(id, query.IsOwner, token) : null;
}
