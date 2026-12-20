using Mediator;
using YuMes.Domain.Repositories;
using YuMes.Application.ProjectMcpServers.Helpers;

namespace YuMes.Application.ProjectMcpServers.Queries;

public sealed record GetProjectMcpServerQuery(Guid ProjectId, Guid ServerId, bool IsOwner) : IQuery<ProjectMcpServerItem?>;

public sealed class GetProjectMcpServerHandler(ProjectMcpAccess access, IProjectMcpServerRepository integrations)
    : IQueryHandler<GetProjectMcpServerQuery, ProjectMcpServerItem?>
{
    public async ValueTask<ProjectMcpServerItem?> Handle(GetProjectMcpServerQuery query, CancellationToken token) =>
        await access.GetAsync(query.ProjectId, query.IsOwner, token) is null
            ? null : await integrations.GetAsync(query.ProjectId, query.ServerId, token);
}
