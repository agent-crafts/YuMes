using Mediator;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectMcpServers.Queries;

public sealed record GetProjectMcpServerQuery(Guid ProjectId, Guid ServerId, bool IsOwner) : IQuery<ProjectMcpServerItem?>;

public sealed class GetProjectMcpServerHandler(ProjectManagementAccess access, IProjectMcpServerRepository integrations)
    : IQueryHandler<GetProjectMcpServerQuery, ProjectMcpServerItem?>
{
    public async ValueTask<ProjectMcpServerItem?> Handle(GetProjectMcpServerQuery query, CancellationToken token) =>
        await access.GetAsync(query.ProjectId, token) is null
            ? null : await integrations.GetAsync(query.ProjectId, query.ServerId, token);
}
