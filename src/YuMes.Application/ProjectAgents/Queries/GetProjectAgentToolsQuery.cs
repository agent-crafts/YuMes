using Mediator;
using YuMes.Application.ProjectAgents.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Queries;

public sealed record GetProjectAgentToolsQuery(
    Guid ProjectId,
    Guid AgentId) : IQuery<IReadOnlyList<ProjectAgentToolSummary>>;

public sealed record ProjectAgentToolSummary(
    Guid Id,
    string Name,
    string DisplayName,
    string Description,
    ToolType Type,
    bool IsAssigned,
    ToolStatus Status,
    bool CanEnable);

public sealed class GetProjectAgentToolsHandler(
    IApplicationContext context,
    IUserRepository users,
    IProjectRepository projects,
    IProjectAgentRepository projectAgents,
    IToolRepository tools,
    IMcpToolRepository remoteTools,
    IMcpServerRepository servers,
    IProjectMcpServerRepository integrations)
    : IQueryHandler<GetProjectAgentToolsQuery, IReadOnlyList<ProjectAgentToolSummary>>
{
    public async ValueTask<IReadOnlyList<ProjectAgentToolSummary>> Handle(
        GetProjectAgentToolsQuery query,
        CancellationToken token)
    {
        if (!await ProjectVersionAccess.CanManageAsync(query.ProjectId, context, users, projects, token))
        {
            return [];
        }

        var agent = await projectAgents.GetTrackedAsync(query.ProjectId, query.AgentId, token);

        if (agent is null || agent.Versions.Count == 0)
        {
            return [];
        }

        var assignments = agent.Tools.ToDictionary(tool => tool.ToolId, tool => tool.Status);
        var catalog = await tools.ListAsync(token);
        var activeServers = (await servers.ListByStatusAsync(enabled: true, token))
            .Select(server => server.Id)
            .ToHashSet();
        var enabledServers = (await integrations.ListAsync(query.ProjectId, token))
            .Where(integration => integration.IsEnabled && activeServers.Contains(integration.ServerId))
            .Select(integration => integration.ServerId)
            .ToArray();
        var enabledRemoteTools = (await remoteTools.ListByServerIdsAsync(enabledServers, token))
            .Select(tool => tool.ToolId)
            .ToHashSet();

        return catalog
            .Where(tool => tool.IsActive || assignments.ContainsKey(tool.Id))
            .OrderBy(tool => tool.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(tool => tool.Id)
            .Select(tool => new ProjectAgentToolSummary(
                tool.Id,
                tool.Name,
                tool.DisplayName,
                tool.Description,
                tool.Type,
                assignments.ContainsKey(tool.Id),
                assignments.GetValueOrDefault(tool.Id, ToolStatus.Disabled),
                tool.IsActive && (tool.Type == ToolType.Native || enabledRemoteTools.Contains(tool.Id))))
            .ToArray();
    }
}
