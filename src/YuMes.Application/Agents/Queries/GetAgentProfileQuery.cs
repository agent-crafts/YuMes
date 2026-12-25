using Mediator;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentProfileQuery(Guid AgentId, bool ProjectVersions = false, Guid? ProjectId = null) : IQuery<AgentProfile?>;

public sealed record AgentProfile(
    AgentDetails Agent,
    bool ProjectVersions,
    IReadOnlyList<AgentToolSummary> Tools,
    AgentToolAssignmentCatalog? AssignmentCatalog);

public sealed class GetAgentProfileHandler(
    IApplicationContext context,
    IUserRepository users,
    ProjectManagementAccess access,
    IAgentRepository agents,
    IProjectAgentRepository assignments,
    IDisciplineRepository disciplines,
    ISender sender)
    : IQueryHandler<GetAgentProfileQuery, AgentProfile?>
{
    public async ValueTask<AgentProfile?> Handle(GetAgentProfileQuery query, CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return null;
        }

        var isOwner = user.Role == UserRole.Owner;
        var projectVersions = !isOwner || query.ProjectVersions || query.ProjectId.HasValue;
        var project = projectVersions && (query.ProjectId ?? context.ProjectId) is Guid projectId
            ? await access.GetAsync(projectId, user, token)
            : null;

        if (project is null && projectVersions)
        {
            return null;
        }

        AgentDetails? details;

        if (project is null)
        {
            details = await sender.Send(new GetAgentQuery(query.AgentId, CatalogOnly: true), token);
        }
        else
        {
            var agent = await agents.GetIdentityByIdAsync(query.AgentId, token);

            if (agent is null)
            {
                return null;
            }

            var assignment = await assignments.GetTrackedAsync(project.Id, agent.Id, token);
            var discipline = await disciplines.GetByIdAsync(agent.DisciplineId, token);
            details = ProjectAgentDetails.From(agent, project, assignment, discipline?.Name);
        }

        if (details is null)
        {
            return null;
        }

        var tools = await sender.Send(new GetAgentToolsQuery(query.AgentId, details.ProjectId), token);
        var catalog = isOwner && !projectVersions
            ? await sender.Send(new GetAgentToolAssignmentCatalogQuery(query.AgentId, null), token)
            : null;
        return new AgentProfile(details, projectVersions, tools, catalog);
    }
}
