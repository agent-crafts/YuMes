using Mediator;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectAgentTools.Queries;

public sealed record ListProjectAgentToolStatusesQuery(Guid ProjectAgentId)
    : IQuery<IReadOnlyDictionary<Guid, ToolStatus>>;

public sealed class ListProjectAgentToolStatusesHandler(
    IProjectAgentRepository agents,
    IProjectAgentToolRepository tools,
    ProjectManagementAccess access)
    : IQueryHandler<ListProjectAgentToolStatusesQuery, IReadOnlyDictionary<Guid, ToolStatus>>
{
    public async ValueTask<IReadOnlyDictionary<Guid, ToolStatus>> Handle(
        ListProjectAgentToolStatusesQuery query,
        CancellationToken token)
    {
        var agent = await agents.GetByIdAsync(query.ProjectAgentId, token);
        if (agent is null || !await access.CanManageCurrentProjectAsync(agent.ProjectId, token))
        {
            return new Dictionary<Guid, ToolStatus>();
        }

        return await tools.ListStatusesAsync(agent.Id, token);
    }
}
