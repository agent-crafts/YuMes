using Mediator;
using YuMes.Application.Projects.Helpers;

namespace YuMes.Application.ProjectMcpServers.Queries;

public sealed record CanManageProjectMcpServersQuery(Guid ProjectId, bool IsOwner) : IQuery<bool>;
public sealed class CanManageProjectMcpServersHandler(ProjectManagementAccess access) : IQueryHandler<CanManageProjectMcpServersQuery, bool>
{
    public async ValueTask<bool> Handle(CanManageProjectMcpServersQuery query, CancellationToken token) =>
        await access.GetAsync(query.ProjectId, token) is not null;
}
