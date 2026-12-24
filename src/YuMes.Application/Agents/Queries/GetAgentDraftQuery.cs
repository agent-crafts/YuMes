using Mediator;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentDraftQuery(
    Guid AgentId,
    Guid? VersionId,
    Guid? SourceVersionId,
    bool Redisplay = false,
    Guid? ProjectId = null,
    bool ProjectVersions = false) : IQuery<AgentDraftResult>;

public sealed record AgentDraftResult(
    AgentSelectionStatus Status,
    AgentDetails? Agent = null,
    AgentVersionDetails? Source = null,
    string Instructions = "",
    string Model = "",
    decimal Temperature = AgentVersion.DefaultTemperature);

public sealed class GetAgentDraftHandler(
    ISender sender,
    IConfigService config,
    IApplicationContext context,
    IUserRepository users,
    ProjectManagementAccess access,
    IAgentRepository agents,
    IProjectAgentRepository assignments,
    IDisciplineRepository disciplines)
    : IQueryHandler<GetAgentDraftQuery, AgentDraftResult>
{
    public async ValueTask<AgentDraftResult> Handle(GetAgentDraftQuery query, CancellationToken token)
    {
        if (query.VersionId.HasValue && query.SourceVersionId.HasValue)
        {
            return new(AgentSelectionStatus.InvalidSelection);
        }

        var agent = await ResolveAgentAsync(query, token);

        if (agent is null)
        {
            return new(AgentSelectionStatus.NotFound);
        }

        var selectedId = query.VersionId ?? query.SourceVersionId;
        var version = selectedId.HasValue ? agent.Versions.SingleOrDefault(v => v.Id == selectedId) : null;
        // An invalid submitted form can still be redisplayed if its optional copy source disappeared.
        if (selectedId.HasValue && version is null && (query.VersionId.HasValue || !query.Redisplay))
        {
            return new(AgentSelectionStatus.NotFound);
        }

        if (query.VersionId.HasValue && version?.Status != AgentVersionStatus.Draft)
        {
            return new(AgentSelectionStatus.InvalidTransition);
        }

        return new(AgentSelectionStatus.Found, agent, query.SourceVersionId.HasValue ? version : null,
            version?.Instructions ?? "",
            version is null ? config.DefaultModel ?? "" : version.HasConfiguredModel ? version.Model : "",
            version?.Temperature ?? AgentVersion.DefaultTemperature);
    }

    private async Task<AgentDetails?> ResolveAgentAsync(GetAgentDraftQuery query, CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return null;
        }

        var projectVersions = query.ProjectVersions || query.ProjectId.HasValue;

        if (user.Role == UserRole.Owner && !projectVersions)
        {
            return await sender.Send(new GetAgentQuery(query.AgentId, CatalogOnly: true), token);
        }

        if (!projectVersions ||
            context.ProjectId is not Guid projectId ||
            (query.ProjectId.HasValue && query.ProjectId != projectId) ||
            await access.GetAsync(projectId, user, token) is not { } project)
        {
            return null;
        }

        var agent = await agents.GetIdentityByIdAsync(query.AgentId, token);

        if (agent is null)
        {
            return null;
        }

        var assignment = await assignments.GetTrackedAsync(project.Id, agent.Id, token);
        var discipline = await disciplines.GetByIdAsync(agent.DisciplineId, token);
        return ProjectAgentDetails.From(agent, project, assignment, discipline?.Name);
    }
}
