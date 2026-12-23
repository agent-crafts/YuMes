using Mediator;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentQuery(
    Guid AgentId,
    bool IncludeVersions = true,
    bool CatalogOnly = false) : IQuery<AgentDetails?>;

public sealed record AgentDetails(
    Guid Id,
    string Name,
    string? Description,
    AgentStatus Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    IReadOnlyList<AgentVersionDetails> Versions,
    Guid? ProjectId = null,
    string? ProjectName = null,
    Guid DisciplineId = default,
    string? DisciplineName = null,
    AgentVersionSummaryDetails? ActiveVersion = null)
{
    internal static AgentDetails From(
        Agent agent,
        AgentStatus status,
        Project? project,
        string? disciplineName,
        bool includeVersions,
        YuMes.Domain.Repositories.AgentVersionSummary? activeVersionSummary)
    {
        IReadOnlyList<AgentVersionDetails> versions;

        if (includeVersions)
        {
            versions = agent.Versions
                .OrderByDescending(v => v.VersionNumber)
                .Select(v => new AgentVersionDetails(
                    v.Id,
                    v.VersionNumber,
                    v.Status,
                    v.Instructions,
                    v.Model,
                    v.Temperature,
                    v.HasConfiguredModel,
                    agent.CanActivate(v),
                    v.ActivatedAtUtc))
                .ToList()
                .AsReadOnly();
        }
        else
        {
            versions = Array.Empty<AgentVersionDetails>();
        }
        AgentVersionSummaryDetails? active;

        if (includeVersions)
        {
            var version = versions.SingleOrDefault(item => item.Status == AgentVersionStatus.Active);
            active = version is null
                ? null
                : new AgentVersionSummaryDetails(
                    version.VersionNumber,
                    version.Instructions,
                    version.Model,
                    version.Temperature,
                    version.ActivatedAtUtc);
        }
        else
        {
            active = activeVersionSummary is null
                ? null
                : new AgentVersionSummaryDetails(
                    activeVersionSummary.VersionNumber,
                    activeVersionSummary.Instructions,
                    activeVersionSummary.Model,
                    activeVersionSummary.Temperature,
                    activeVersionSummary.ActivatedAtUtc);
        }

        return new(agent.Id, agent.Name, agent.Description, status, agent.CreatedAtUtc, agent.UpdatedAtUtc,
            versions, project?.Id, project?.Name, agent.DisciplineId, disciplineName, active);
    }
}

public sealed record AgentVersionSummaryDetails(
    int VersionNumber,
    string Instructions,
    string Model,
    decimal Temperature,
    DateTimeOffset? ActivatedAtUtc);

public sealed record AgentVersionDetails(
    Guid Id,
    int VersionNumber,
    AgentVersionStatus Status,
    string Instructions,
    string Model,
    decimal Temperature,
    bool HasConfiguredModel,
    bool CanActivate,
    DateTimeOffset? ActivatedAtUtc);

public sealed class GetAgentHandler(
    IAgentRepository agents,
    IProjectAgentRepository projectAgents,
    IProjectRepository projects,
    IApplicationContext context,
    IDisciplineRepository disciplines)
    : IQueryHandler<GetAgentQuery, AgentDetails?>
{
    public async ValueTask<AgentDetails?> Handle(GetAgentQuery query, CancellationToken token)
    {
        var agent = query.IncludeVersions
            ? await agents.GetByIdAsync(query.AgentId, token)
            : await agents.GetIdentityByIdAsync(query.AgentId, token);

        if (agent is null)
        {
            return null;
        }

        var project = !query.CatalogOnly && context.ProjectId is Guid projectId
            ? await projects.GetByIdAsync(projectId, token)
            : null;
        var status = project is null
            ? AgentStatus.Disabled
            : await projectAgents.GetStatusAsync(project.Id, agent.Id, token);
        var discipline = await disciplines.GetByIdAsync(agent.DisciplineId, token);
        var activeVersion = query.IncludeVersions
            ? null
            : await agents.GetActiveVersionSummaryAsync(agent.Id, token);
        return AgentDetails.From(agent, status, project, discipline?.Name, query.IncludeVersions, activeVersion);
    }
}
