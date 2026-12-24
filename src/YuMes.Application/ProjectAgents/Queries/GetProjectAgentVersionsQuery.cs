using Mediator;
using YuMes.Application.Agents.Queries;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Queries;

public sealed record GetProjectAgentVersionsQuery(Guid ProjectId, Guid AgentId) : IQuery<AgentDetails?>;

public sealed class GetProjectAgentVersionsHandler(
    IProjectAgentRepository assignments,
    IAgentRepository agents,
    ProjectManagementAccess access,
    IProjectRepository projects,
    IDisciplineRepository disciplines)
    : IQueryHandler<GetProjectAgentVersionsQuery, AgentDetails?>
{
    public async ValueTask<AgentDetails?> Handle(GetProjectAgentVersionsQuery query, CancellationToken token)
    {
        if (!await access.CanManageCurrentProjectAsync(query.ProjectId, token))
        {
            return null;
        }

        var agent = await agents.GetIdentityByIdAsync(query.AgentId, token);
        var project = await projects.GetByIdAsync(query.ProjectId, token);

        if (agent is null || project is null)
        {
            return null;
        }

        var assignment = await assignments.GetTrackedAsync(query.ProjectId, query.AgentId, token);
        var discipline = await disciplines.GetByIdAsync(agent.DisciplineId, token);
        var versions = assignment?.Versions
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new AgentVersionDetails(
                v.Id,
                v.VersionNumber,
                v.Status,
                v.Instructions,
                v.Model,
                v.Temperature,
                v.HasConfiguredModel,
                v.HasConfiguredModel && v.Status is (AgentVersionStatus.Draft or AgentVersionStatus.Archived),
                v.ActivatedAtUtc))
            .ToArray() ?? [];
        var active = versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active);

        return new AgentDetails(
            agent.Id,
            agent.Name,
            agent.Description,
            assignment?.Status ?? AgentStatus.Disabled,
            agent.CreatedAtUtc,
            agent.UpdatedAtUtc,
            versions,
            project.Id,
            project.Name,
            agent.DisciplineId,
            discipline?.Name,
            active is null
                ? null
                : new AgentVersionSummaryDetails(
                    active.VersionNumber,
                    active.Instructions,
                    active.Model,
                    active.Temperature,
                    active.ActivatedAtUtc));
    }
}
