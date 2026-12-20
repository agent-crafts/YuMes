using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectTools.Queries;

public sealed record GetProjectToolScopeQuery(Guid? ProjectId, bool IsOwner) : IQuery<Project?>;

public sealed class GetProjectToolScopeHandler(ProjectMcpAccess access, IApplicationContext application)
    : IQueryHandler<GetProjectToolScopeQuery, Project?>
{
    public async ValueTask<Project?> Handle(GetProjectToolScopeQuery query, CancellationToken token) =>
        (query.ProjectId ?? application.ProjectId) is Guid id
            ? await access.GetAsync(id, query.IsOwner, token) : null;
}
