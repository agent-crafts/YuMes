using Mediator;
using YuMes.Application.McpServers.Models;
using YuMes.Application.ProjectMcpServers.Queries;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Services;

namespace YuMes.Application.Tools.Queries;

public sealed record GetToolCatalogQuery(ToolType Type, Guid? ServerId, Guid? ProjectId, bool IsOwner)
    : IQuery<ToolCatalogPage?>;
public sealed record ToolCatalogPage(Project? Project, ToolCatalogResult Catalog, McpToolSyncAvailability? SyncAvailability);

public sealed class GetToolCatalogPageHandler(ISender sender, IApplicationContext application)
    : IQueryHandler<GetToolCatalogQuery, ToolCatalogPage?>
{
    public async ValueTask<ToolCatalogPage?> Handle(GetToolCatalogQuery query, CancellationToken token)
    {
        var project = await sender.Send(new GetProjectToolScopeQuery(query.ProjectId, query.IsOwner), token);
        if (project is null && (query.ProjectId.HasValue || !query.IsOwner)) return null;
        var catalog = await sender.Send(new ListToolsQuery(query.Type, query.ServerId, project?.Id, query.IsOwner), token);
        McpToolSyncAvailability? sync = null;
        if (catalog.SelectedServer is { } server && query.IsOwner)
        {
            var integration = project is null ? null : await sender.Send(new GetProjectMcpServerQuery(project.Id, server.Id, query.IsOwner), token);
            sync = McpToolSyncAvailability.Evaluate(server, project?.Id, application.ProjectId, integration, query.IsOwner);
        }
        return new(project, catalog, sync);
    }
}
