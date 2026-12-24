using Mediator;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectTools.Queries;

public sealed record ListProjectToolStatusesQuery(Guid ProjectId, bool IsOwner) : IQuery<IReadOnlyDictionary<Guid, ToolStatus>>;

public sealed class ListProjectToolStatusesHandler(ProjectManagementAccess access, IProjectToolRepository tools)
    : IQueryHandler<ListProjectToolStatusesQuery, IReadOnlyDictionary<Guid, ToolStatus>>
{
    public async ValueTask<IReadOnlyDictionary<Guid, ToolStatus>> Handle(ListProjectToolStatusesQuery query, CancellationToken token) =>
        await access.GetAsync(query.ProjectId, token) is not null
            ? await tools.ListStatusesAsync(query.ProjectId, token) : new Dictionary<Guid, ToolStatus>();
}
