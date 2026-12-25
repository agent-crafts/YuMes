using Mediator;
using YuMes.Application.Agents.Queries;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Queries;

public sealed record GetProjectAgentVersionsQuery(Guid ProjectId, Guid AgentId, bool ExplicitScope = false) : IQuery<AgentDetails?>;

public sealed class GetProjectAgentVersionsHandler(
    IProjectAgentRepository assignments,
    IAgentRepository agents,
    ProjectManagementAccess access,
    IApplicationContext context,
    IDisciplineRepository disciplines)
    : IQueryHandler<GetProjectAgentVersionsQuery, AgentDetails?>
{
    public async ValueTask<AgentDetails?> Handle(GetProjectAgentVersionsQuery query, CancellationToken token)
    {
        if ((!query.ExplicitScope && context.ProjectId != query.ProjectId) ||
            await access.GetAsync(query.ProjectId, token) is not { } project)
        {
            return null;
        }

        var agent = await agents.GetIdentityByIdAsync(query.AgentId, token);
        if (agent is null)
        {
            return null;
        }

        var assignment = await assignments.GetTrackedAsync(query.ProjectId, query.AgentId, token);
        var discipline = await disciplines.GetByIdAsync(agent.DisciplineId, token);
        return ProjectAgentDetails.From(agent, project, assignment, discipline?.Name);
    }
}

internal static class ProjectAgentDetails
{
    internal static AgentDetails From(Agent agent, Project project, ProjectAgent? assignment, string? disciplineName)
    {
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
            disciplineName,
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
