using Mediator;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Queries;

public sealed record GetToolProfileQuery(
    Guid ToolId,
    Guid? ProjectId = null,
    bool IsOwner = false) : IQuery<ToolProfilePage?>;

public sealed record ToolProfileResult(
    ToolSummary Tool,
    IReadOnlyList<AgentSummary> AvailableAgents,
    bool CanManageStatus = false,
    Guid? IntegrationId = null,
    string? IntegrationName = null,
    IReadOnlyDictionary<Guid, int>? ProjectAgentToolCounts = null);

public sealed record ToolProfilePage(Project? Project, ToolProfileResult Profile);

public sealed class GetToolProfileHandler(
    ISender sender,
    IToolRepository tools,
    IAgentRepository agents,
    IProjectToolRepository projectTools,
    IMcpToolRepository remoteTools,
    IProjectMcpServerRepository integrations,
    IMcpServerRepository servers,
    IProjectAgentRepository projectAgents)
    : IQueryHandler<GetToolProfileQuery, ToolProfilePage?>
{
    public async ValueTask<ToolProfilePage?> Handle(GetToolProfileQuery query, CancellationToken token)
    {
        var project = await sender.Send(new GetProjectToolScopeQuery(query.ProjectId, query.IsOwner), token);

        if (project is null && (query.ProjectId.HasValue || !query.IsOwner))
        {
            return null;
        }

        var tool = await tools.GetByIdAsync(query.ToolId, token);

        if (tool is null)
        {
            return null;
        }

        var statuses = project is not null
            ? await projectTools.ListStatusesAsync(project.Id, token)
            : new Dictionary<Guid, ToolStatus>();
        var canManageStatus = project is not null;
        Guid? integrationId = null;
        string? integrationName = null;

        if (tool.Type == ToolType.Mcp)
        {
            var remote = await remoteTools.GetByToolIdAsync(tool.Id, token);

            if (remote is null)
            {
                canManageStatus = false;
            }
            else
            {
                integrationId = remote.McpServerId;
                integrationName = (await servers.GetByIdAsync(remote.McpServerId, token))?.Name;

                if (project is not null)
                {
                    canManageStatus = statuses.GetValueOrDefault(tool.Id, ToolStatus.Disabled) == ToolStatus.Active ||
                        (await integrations.GetAsync(project.Id, remote.McpServerId, token))?.IsEnabled == true;
                }
            }
        }

        var summary = ToolSummary.From(tool, statuses.GetValueOrDefault(tool.Id, ToolStatus.Disabled),
            includeSchema: true, includeAssignments: query.IsOwner);
        IReadOnlyList<AgentSummary> profileAgents;
        IReadOnlyDictionary<Guid, int>? agentToolCounts = null;

        if (query.IsOwner)
        {
            profileAgents = await agents.ListAsync(token);

            if (project is not null)
            {
                agentToolCounts = (await agents.ListForProjectAsync(project.Id, token))
                    .ToDictionary(agent => agent.Id, agent => agent.ActiveToolCount);
            }
        }
        else
        {
            var registered = await projectAgents.ListStatusesAsync(project!.Id, token);
            var assignedIds = tool.Permissions.Select(p => p.AgentId).ToHashSet();
            var scoped = (await agents.ListForProjectAsync(project.Id, token))
                .Where(agent => registered.ContainsKey(agent.Id) && assignedIds.Contains(agent.Id))
                .ToArray();
            profileAgents = scoped
                .Select(agent => new AgentSummary(
                    agent.Id,
                    agent.Name,
                    agent.DisciplineName,
                    agent.Status,
                    agent.ActiveVersionNumber,
                    agent.ActiveModel))
                .ToArray();
            agentToolCounts = scoped.ToDictionary(agent => agent.Id, agent => agent.ActiveToolCount);
            summary = summary with
            {
                AssignedAgentIds = scoped.Select(agent => agent.Id).ToArray(),
                AssignedAgentCount = scoped.Length
            };
        }

        var profile = new ToolProfileResult(
            summary,
            profileAgents,
            canManageStatus,
            integrationId,
            integrationName,
            agentToolCounts);
        return new ToolProfilePage(project, profile);
    }
}
