using Mediator;
using YuMes.Domain.Repositories;
using YuMes.Application.ProjectMcpServers.Helpers;

namespace YuMes.Application.ProjectMcpServers.Queries;

public sealed record ProjectMcpServerList(Guid ProjectId, string ProjectName, IReadOnlyList<ProjectMcpServerItem> Items);
public sealed record ListProjectMcpServersQuery(Guid ProjectId, bool IsOwner) : IQuery<ProjectMcpServerList?>;
public sealed class ListProjectMcpServersHandler(ProjectMcpAccess access, IProjectMcpServerRepository integrations)
    : IQueryHandler<ListProjectMcpServersQuery, ProjectMcpServerList?>
{
    public async ValueTask<ProjectMcpServerList?> Handle(ListProjectMcpServersQuery query, CancellationToken token)
    {
        var project = await access.GetAsync(query.ProjectId, query.IsOwner, token);
        return project is null ? null : new(project.Id, project.Name, await integrations.ListAsync(query.ProjectId, token));
    }
}
