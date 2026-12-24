using Mediator;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Services;

namespace YuMes.Application.Projects.Queries;

public sealed record GetManageableProjectQuery(
    Guid? ProjectId = null) : IQuery<Project?>;

public sealed class GetManageableProjectHandler(
    ProjectManagementAccess access,
    IApplicationContext application)
    : IQueryHandler<GetManageableProjectQuery, Project?>
{
    public async ValueTask<Project?> Handle(
        GetManageableProjectQuery query,
        CancellationToken token)
    {
        var projectId = query.ProjectId ?? application.ProjectId;

        if (projectId is null)
        {
            return null;
        }

        return await access.GetAsync(projectId.Value, token);
    }
}
