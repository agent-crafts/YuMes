using Mediator;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tools.Queries;

public sealed record GetScopedToolProfileQuery(Guid ToolId, Guid? ProjectId, bool IsOwner)
    : IQuery<ScopedToolProfile?>;
public sealed record ScopedToolProfile(Project? Project, ToolProfileResult Profile);

public sealed class GetScopedToolProfileHandler(ISender sender)
    : IQueryHandler<GetScopedToolProfileQuery, ScopedToolProfile?>
{
    public async ValueTask<ScopedToolProfile?> Handle(GetScopedToolProfileQuery query, CancellationToken token)
    {
        var project = await sender.Send(new GetProjectToolScopeQuery(query.ProjectId, query.IsOwner), token);
        if (project is null && (query.ProjectId.HasValue || !query.IsOwner)) return null;
        var profile = await sender.Send(new GetToolProfileQuery(query.ToolId, project?.Id, query.IsOwner), token);
        return profile is null ? null : new(project, profile);
    }
}
