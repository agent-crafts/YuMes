using Mediator;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentToolsQuery(Guid AgentId, Guid? ProjectId = null) : IQuery<IReadOnlyList<AgentToolSummary>>;

public sealed record AgentToolSummary(
    Guid Id,
    string Name,
    string DisplayName,
    string Description,
    ToolType Type,
    ToolStatus Status = ToolStatus.Disabled,
    int AgentCount = 0,
    string? IntegrationName = null,
    bool CanManageStatus = false);

public sealed class GetAgentToolsHandler(
    IToolRepository tools,
    IProjectToolRepository projectTools,
    IMcpToolRepository mcpTools,
    IMcpServerRepository servers,
    IProjectMcpServerRepository projectIntegrations)
    : IQueryHandler<GetAgentToolsQuery, IReadOnlyList<AgentToolSummary>>
{
    public async ValueTask<IReadOnlyList<AgentToolSummary>> Handle(GetAgentToolsQuery query, CancellationToken token)
    {
        var statuses = query.ProjectId is Guid projectId
            ? await projectTools.ListStatusesAsync(projectId, token)
            : new Dictionary<Guid, ToolStatus>();

        var assigned = (await tools.ListAsync(token))
            .Where(tool => tool.IsAllowed(query.AgentId))
            .OrderBy(tool => tool.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(tool => tool.Id)
            .Select(tool => new AgentToolSummary(
                tool.Id,
                tool.Name,
                tool.DisplayName,
                tool.Description,
                tool.Type,
                statuses.GetValueOrDefault(tool.Id, ToolStatus.Disabled),
                tool.Permissions.Select(p => p.AgentId).Distinct().Count(),
                CanManageStatus: query.ProjectId.HasValue
                    && (tool.Type == ToolType.Native || statuses.GetValueOrDefault(tool.Id) == ToolStatus.Active)))
            .ToArray();

        if (!assigned.Any(tool => tool.Type == ToolType.Mcp))
        {
            return assigned;
        }

        var integrations = (await servers.ListByStatusAsync(enabled: null, token)).ToDictionary(server => server.Id);
        var remotes = await mcpTools.ListByServerIdsAsync(integrations.Keys.ToArray(), token);
        var integrationNames = remotes.ToDictionary(remote => remote.ToolId, remote => integrations[remote.McpServerId].Name);
        var enabledServers = query.ProjectId is Guid selectedProject
            ? (await projectIntegrations.ListAsync(selectedProject, token))
                .Where(integration => integration.IsEnabled)
                .Select(integration => integration.ServerId)
                .ToHashSet()
            : new HashSet<Guid>();
        var enabledTools = remotes
            .Where(remote => enabledServers.Contains(remote.McpServerId))
            .Select(remote => remote.ToolId)
            .ToHashSet();
        return assigned.Select(tool => tool with
        {
            IntegrationName = integrationNames.GetValueOrDefault(tool.Id),
            CanManageStatus = tool.CanManageStatus || enabledTools.Contains(tool.Id)
        }).ToArray();
    }
}
