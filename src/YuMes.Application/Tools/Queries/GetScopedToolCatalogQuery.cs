using Mediator;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tools.Queries;

public sealed record GetScopedToolCatalogQuery(ToolType Type, Guid? ServerId, Guid? ProjectId, bool IsOwner)
    : IQuery<ScopedToolCatalog?>;
public sealed record ScopedToolCatalog(Project? Project, ToolCatalogResult Catalog);

public sealed class GetScopedToolCatalogHandler(ISender sender)
    : IQueryHandler<GetScopedToolCatalogQuery, ScopedToolCatalog?>
{
    public async ValueTask<ScopedToolCatalog?> Handle(GetScopedToolCatalogQuery query, CancellationToken token)
    {
        var project = await sender.Send(new GetProjectToolScopeQuery(query.ProjectId, query.IsOwner), token);
        if (project is null && (query.ProjectId.HasValue || !query.IsOwner)) return null;
        var catalog = await sender.Send(new ListToolsQuery(query.Type, query.ServerId, project?.Id, query.IsOwner), token);
        return new(project, catalog);
    }
}
